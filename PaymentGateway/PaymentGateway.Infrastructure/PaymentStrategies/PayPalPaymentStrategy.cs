using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using PaymentGateway.Application.Interfaces;
using PaymentGateway.Domain.Entities;
using PaymentGateway.Domain.Enums;

namespace PaymentGateway.Infrastructure.PaymentStrategies;

public class PayPalPaymentStrategy : IPaymentStrategy
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly string _clientId;
    private readonly string _secret;
    private readonly string _baseUrl;

    public PayPalPaymentStrategy(IHttpClientFactory httpClientFactory, IConfiguration configuration)
    {
        _httpClientFactory = httpClientFactory;
        _clientId = configuration["PaymentProviders:PayPal:ClientId"] ?? throw new ArgumentNullException("PayPal ClientId is missing");
        _secret = configuration["PaymentProviders:PayPal:Secret"] ?? throw new ArgumentNullException("PayPal Secret is missing");
        _baseUrl = configuration["PaymentProviders:PayPal:BaseUrl"] ?? "https://api-m.sandbox.paypal.com";
    }

    public PaymentProvider Provider => PaymentProvider.PayPal;

    public async Task<PaymentInitializationResult> InitializePaymentAsync(Order order)
    {
        try
        {
            var accessToken = await GetAccessTokenAsync();
            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            var requestBody = new
            {
                intent = "CAPTURE",
                purchase_units = new[]
                {
                    new
                    {
                        reference_id = order.Id.ToString(),
                        amount = new
                        {
                            currency_code = order.Currency,
                            value = order.Amount.ToString("F2")
                        }
                    }
                }
            };

            var response = await client.PostAsync($"{_baseUrl}/v2/checkout/orders",
                new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json"));

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                return new PaymentInitializationResult(false, null, null, $"PayPal error: {error}");
            }

            var content = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(content);
            var id = doc.RootElement.GetProperty("id").GetString();

            // Extract approval link
            string? approvalUrl = null;
            foreach (var link in doc.RootElement.GetProperty("links").EnumerateArray())
            {
                if (link.GetProperty("rel").GetString() == "approve")
                {
                    approvalUrl = link.GetProperty("href").GetString();
                    break;
                }
            }

            return new PaymentInitializationResult(true, id, approvalUrl, null);
        }
        catch (Exception ex)
        {
            return new PaymentInitializationResult(false, null, null, ex.Message);
        }
    }

    public async Task<PaymentVerificationResult> VerifyPaymentAsync(object payload)
    {
        try
        {
            string? payPalOrderId = payload as string;
            if (string.IsNullOrEmpty(payPalOrderId))
            {
                return new PaymentVerificationResult(false, null, "Invalid payload for PayPal verification");
            }

            var accessToken = await GetAccessTokenAsync();
            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            var response = await client.PostAsync($"{_baseUrl}/v2/checkout/orders/{payPalOrderId}/capture",
                new StringContent("", Encoding.UTF8, "application/json"));

            if (!response.IsSuccessStatusCode)
            {
                 var error = await response.Content.ReadAsStringAsync();
                 return new PaymentVerificationResult(false, payPalOrderId, $"PayPal capture error: {error}");
            }

            var content = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(content);
            var status = doc.RootElement.GetProperty("status").GetString();

            if (status == "COMPLETED")
            {
                return new PaymentVerificationResult(true, payPalOrderId, null);
            }

            return new PaymentVerificationResult(false, payPalOrderId, $"PayPal status: {status}");
        }
        catch (Exception ex)
        {
            return new PaymentVerificationResult(false, null, ex.Message);
        }
    }

    private async Task<string> GetAccessTokenAsync()
    {
        var client = _httpClientFactory.CreateClient();
        var authString = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_clientId}:{_secret}"));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", authString);

        var requestData = new List<KeyValuePair<string, string>>
        {
            new KeyValuePair<string, string>("grant_type", "client_credentials")
        };

        var response = await client.PostAsync($"{_baseUrl}/v1/oauth2/token", new FormUrlEncodedContent(requestData));
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(content);
        return doc.RootElement.GetProperty("access_token").GetString()!;
    }
}

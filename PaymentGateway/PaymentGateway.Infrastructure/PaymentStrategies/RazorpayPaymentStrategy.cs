using Microsoft.Extensions.Configuration;
using PaymentGateway.Application.Interfaces;
using PaymentGateway.Domain.Entities;
using PaymentGateway.Domain.Enums;
using Razorpay.Api;
using Order = PaymentGateway.Domain.Entities.Order;

namespace PaymentGateway.Infrastructure.PaymentStrategies;

public class RazorpayPaymentStrategy : IPaymentStrategy
{
    private readonly string _key;
    private readonly string _secret;

    public RazorpayPaymentStrategy(IConfiguration configuration)
    {
        _key = configuration["PaymentProviders:Razorpay:Key"] ?? throw new ArgumentNullException("Razorpay Key is missing");
        _secret = configuration["PaymentProviders:Razorpay:Secret"] ?? throw new ArgumentNullException("Razorpay Secret is missing");
    }

    public PaymentProvider Provider => PaymentProvider.Razorpay;

    public async Task<PaymentInitializationResult> InitializePaymentAsync(Order order)
    {
        try
        {
            var client = new RazorpayClient(_key, _secret);

            Dictionary<string, object> options = new Dictionary<string, object>();
            options.Add("amount", (int)(order.Amount * 100)); // amount in the smallest currency unit
            options.Add("currency", order.Currency);
            options.Add("receipt", order.Id.ToString());

            Razorpay.Api.Order razorpayOrder = client.Order.Create(options);
            string orderId = razorpayOrder["id"].ToString();

            return new PaymentInitializationResult(true, orderId, orderId, null);
        }
        catch (Exception ex)
        {
            return new PaymentInitializationResult(false, null, null, ex.Message);
        }
    }

    public async Task<PaymentVerificationResult> VerifyPaymentAsync(object payload)
    {
        // Razorpay verification usually involves checking signature
        // Payload should contain razorpay_order_id, razorpay_payment_id, razorpay_signature

        try
        {
            RazorpayVerificationPayload? verificationPayload = null;

            if (payload is RazorpayVerificationPayload dto)
            {
                verificationPayload = dto;
            }
            else if (payload is System.Text.Json.JsonElement jsonElement)
            {
                verificationPayload = System.Text.Json.JsonSerializer.Deserialize<RazorpayVerificationPayload>(jsonElement.GetRawText(), new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }

            if (verificationPayload != null)
            {
                var attributes = new Dictionary<string, string>
                {
                    { "razorpay_order_id", verificationPayload.OrderId },
                    { "razorpay_payment_id", verificationPayload.PaymentId },
                    { "razorpay_signature", verificationPayload.Signature }
                };

                Utils.verifyPaymentSignature(attributes);
                return new PaymentVerificationResult(true, verificationPayload.OrderId, null);
            }

            return new PaymentVerificationResult(false, null, "Invalid payload for Razorpay verification");
        }
        catch (Exception ex)
        {
            return new PaymentVerificationResult(false, null, ex.Message);
        }
    }
}

public class RazorpayVerificationPayload
{
    public string OrderId { get; set; } = string.Empty;
    public string PaymentId { get; set; } = string.Empty;
    public string Signature { get; set; } = string.Empty;
}

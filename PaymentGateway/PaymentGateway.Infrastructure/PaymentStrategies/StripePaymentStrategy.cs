using Microsoft.Extensions.Configuration;
using PaymentGateway.Application.Interfaces;
using PaymentGateway.Domain.Entities;
using PaymentGateway.Domain.Enums;
using Stripe;

namespace PaymentGateway.Infrastructure.PaymentStrategies;

public class StripePaymentStrategy : IPaymentStrategy
{
    private readonly string _secretKey;

    public StripePaymentStrategy(IConfiguration configuration)
    {
        _secretKey = configuration["PaymentProviders:Stripe:SecretKey"] ?? throw new ArgumentNullException("Stripe SecretKey is missing");
        StripeConfiguration.ApiKey = _secretKey;
    }

    public PaymentProvider Provider => PaymentProvider.Stripe;

    public async Task<PaymentInitializationResult> InitializePaymentAsync(Order order)
    {
        try
        {
            var options = new PaymentIntentCreateOptions
            {
                Amount = (long)(order.Amount * 100), // Stripe uses cents
                Currency = order.Currency.ToLower(),
                PaymentMethodTypes = new List<string> { "card" },
                Metadata = new Dictionary<string, string>
                {
                    { "OrderId", order.Id.ToString() },
                    { "ExternalSoftwareId", order.ExternalSoftwareId }
                }
            };

            var service = new PaymentIntentService();
            var intent = await service.CreateAsync(options);

            return new PaymentInitializationResult(true, intent.Id, intent.ClientSecret, null);
        }
        catch (Exception ex)
        {
            return new PaymentInitializationResult(false, null, null, ex.Message);
        }
    }

    public async Task<PaymentVerificationResult> VerifyPaymentAsync(object payload)
    {
        // For Stripe, payload could be a PaymentIntent ID or a Webhook Event object
        // In this simple implementation, we expect the PaymentIntentId as string or a specific DTO

        try
        {
            string? paymentIntentId = payload as string;
            if (string.IsNullOrEmpty(paymentIntentId))
            {
                 // Handle complex payload if needed (e.g. from webhook)
                 return new PaymentVerificationResult(false, null, "Invalid payload for Stripe verification");
            }

            var service = new PaymentIntentService();
            var intent = await service.GetAsync(paymentIntentId);

            if (intent.Status == "succeeded")
            {
                return new PaymentVerificationResult(true, intent.Id, null);
            }

            return new PaymentVerificationResult(false, intent.Id, $"Stripe status: {intent.Status}");
        }
        catch (Exception ex)
        {
            return new PaymentVerificationResult(false, null, ex.Message);
        }
    }
}

using PaymentGateway.Domain.Entities;
using PaymentGateway.Domain.Enums;

namespace PaymentGateway.Application.Interfaces;

public interface IPaymentStrategy
{
    PaymentProvider Provider { get; }
    Task<PaymentInitializationResult> InitializePaymentAsync(Order order);
    Task<PaymentVerificationResult> VerifyPaymentAsync(object payload);
}

public record PaymentInitializationResult(bool IsSuccess, string? ProviderTransactionId, string? CheckoutToken, string? ErrorMessage);
public record PaymentVerificationResult(bool IsSuccess, string? ProviderTransactionId, string? ErrorMessage);

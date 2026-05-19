using PaymentGateway.Domain.Enums;

namespace PaymentGateway.Domain.Entities;

public class Order
{
    public Guid Id { get; set; }
    public string ExternalSoftwareId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public PaymentStatus PaymentStatus { get; set; }
    public PaymentProvider PaymentProvider { get; set; }
    public string? ProviderTransactionId { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? ErrorMessage { get; set; }
}

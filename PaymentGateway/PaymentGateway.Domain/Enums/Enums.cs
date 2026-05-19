namespace PaymentGateway.Domain.Enums;

public enum PaymentStatus
{
    Pending,
    Success,
    Failed,
    Refunded
}

public enum PaymentProvider
{
    Stripe,
    Razorpay,
    PayPal
}

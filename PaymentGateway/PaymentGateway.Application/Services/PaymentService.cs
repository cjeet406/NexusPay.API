using PaymentGateway.Application.Interfaces;
using PaymentGateway.Domain.Entities;
using PaymentGateway.Domain.Enums;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace PaymentGateway.Application.Services;

public class PaymentService
{
    private readonly IEnumerable<IPaymentStrategy> _strategies;
    private readonly IOrderRepository _orderRepository;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(IEnumerable<IPaymentStrategy> strategies, IOrderRepository orderRepository, ILogger<PaymentService> logger)
    {
        _strategies = strategies;
        _orderRepository = orderRepository;
        _logger = logger;
    }

    public async Task<PaymentInitializationResponse> InitializePaymentAsync(InitializePaymentRequest request)
    {
        _logger.LogInformation("Initializing payment for ExternalSoftwareId: {ExternalSoftwareId}, Amount: {Amount} {Currency} via {Provider}",
            request.ExternalSoftwareId, request.Amount, request.Currency, request.PaymentProvider);

        var order = new Order
        {
            Id = Guid.NewGuid(),
            ExternalSoftwareId = request.ExternalSoftwareId,
            Amount = request.Amount,
            Currency = request.Currency,
            PaymentProvider = request.PaymentProvider,
            PaymentStatus = PaymentStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        await _orderRepository.AddAsync(order);

        var strategy = _strategies.FirstOrDefault(s => s.Provider == request.PaymentProvider);
        if (strategy == null)
        {
            _logger.LogError("Payment provider {Provider} not supported", request.PaymentProvider);
            throw new NotSupportedException($"Payment provider {request.PaymentProvider} is not supported.");
        }

        var result = await strategy.InitializePaymentAsync(order);

        if (result.IsSuccess)
        {
            order.ProviderTransactionId = result.ProviderTransactionId;
            await _orderRepository.UpdateAsync(order);
            _logger.LogInformation("Payment initialized successfully for OrderId: {OrderId}, ProviderTransactionId: {ProviderTransactionId}",
                order.Id, order.ProviderTransactionId);
        }
        else
        {
            order.PaymentStatus = PaymentStatus.Failed;
            order.ErrorMessage = result.ErrorMessage;
            await _orderRepository.UpdateAsync(order);
            _logger.LogError("Payment initialization failed for OrderId: {OrderId}. Error: {ErrorMessage}", order.Id, result.ErrorMessage);
        }

        return new PaymentInitializationResponse(order.Id, result.IsSuccess, result.CheckoutToken, result.ErrorMessage);
    }

    public async Task<PaymentVerificationResponse> VerifyPaymentAsync(PaymentProvider provider, object payload)
    {
        _logger.LogInformation("Verify payment call for provider: {Provider}", provider);
        var strategy = _strategies.FirstOrDefault(s => s.Provider == provider);
        if (strategy == null)
        {
            _logger.LogError("Payment provider {Provider} not supported", provider);
            throw new NotSupportedException($"Payment provider {provider} is not supported.");
        }

        object effectivePayload = payload;
        if (payload is JsonElement jsonElement)
        {
            if (jsonElement.ValueKind == JsonValueKind.String)
            {
                effectivePayload = jsonElement.GetString()!;
            }
            // For complex objects, strategies can handle JsonElement directly or we can deserialize here
        }

        var result = await strategy.VerifyPaymentAsync(effectivePayload);

        if (string.IsNullOrEmpty(result.ProviderTransactionId))
        {
            _logger.LogError("Verification failed: ProviderTransactionId is missing in the result");
            return new PaymentVerificationResponse(false, "Verification failed: ProviderTransactionId is missing");
        }

        var order = await _orderRepository.GetByProviderTransactionIdAsync(result.ProviderTransactionId);
        if (order == null)
        {
            _logger.LogError("Order not found for ProviderTransactionId: {ProviderTransactionId}", result.ProviderTransactionId);
            return new PaymentVerificationResponse(false, "Order not found");
        }

        if (result.IsSuccess)
        {
            order.PaymentStatus = PaymentStatus.Success;
            _logger.LogInformation("Payment verified successfully for OrderId: {OrderId}", order.Id);
        }
        else
        {
            order.PaymentStatus = PaymentStatus.Failed;
            order.ErrorMessage = result.ErrorMessage;
            _logger.LogError("Payment verification failed for OrderId: {OrderId}. Error: {ErrorMessage}", order.Id, result.ErrorMessage);
        }

        await _orderRepository.UpdateAsync(order);
        return new PaymentVerificationResponse(result.IsSuccess, result.ErrorMessage);
    }
}

public record InitializePaymentRequest(decimal Amount, string Currency, PaymentProvider PaymentProvider, string ExternalSoftwareId);
public record PaymentInitializationResponse(Guid OrderId, bool IsSuccess, string? CheckoutToken, string? ErrorMessage);
public record PaymentVerificationResponse(bool IsSuccess, string? ErrorMessage);

using PaymentGateway.Domain.Entities;

namespace PaymentGateway.Application.Interfaces;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id);
    Task<Order?> GetByProviderTransactionIdAsync(string providerTransactionId);
    Task AddAsync(Order order);
    Task UpdateAsync(Order order);
}

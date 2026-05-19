using System.Data;
using Dapper;
using Microsoft.Extensions.Configuration;
using Npgsql;
using PaymentGateway.Application.Interfaces;
using PaymentGateway.Domain.Entities;

namespace PaymentGateway.Infrastructure.Persistence;

public class OrderRepository : IOrderRepository
{
    private readonly string _connectionString;

    public OrderRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") ?? throw new ArgumentNullException("Connection string not found");
    }

    private IDbConnection CreateConnection() => new NpgsqlConnection(_connectionString);

    public async Task<Order?> GetByIdAsync(Guid id)
    {
        using var connection = CreateConnection();
        return await connection.QueryFirstOrDefaultAsync<Order>(
            "SELECT * FROM fn_GetOrderById(@p_Id)",
            new { p_Id = id });
    }

    public async Task<Order?> GetByProviderTransactionIdAsync(string providerTransactionId)
    {
        using var connection = CreateConnection();
        return await connection.QueryFirstOrDefaultAsync<Order>(
            "SELECT * FROM fn_GetOrderByProviderTransactionId(@p_ProviderTransactionId)",
            new { p_ProviderTransactionId = providerTransactionId });
    }

    public async Task AddAsync(Order order)
    {
        using var connection = CreateConnection();
        var parameters = new DynamicParameters();
        parameters.Add("p_Id", order.Id);
        parameters.Add("p_ExternalSoftwareId", order.ExternalSoftwareId);
        parameters.Add("p_Amount", order.Amount);
        parameters.Add("p_Currency", order.Currency);
        parameters.Add("p_PaymentStatus", order.PaymentStatus.ToString());
        parameters.Add("p_PaymentProvider", order.PaymentProvider.ToString());
        parameters.Add("p_CreatedAt", order.CreatedAt);

        await connection.ExecuteAsync("CALL sp_InsertOrder(@p_Id, @p_ExternalSoftwareId, @p_Amount, @p_Currency, @p_PaymentStatus, @p_PaymentProvider, @p_CreatedAt)", parameters);
    }

    public async Task UpdateAsync(Order order)
    {
        using var connection = CreateConnection();
        var parameters = new DynamicParameters();
        parameters.Add("p_Id", order.Id);
        parameters.Add("p_PaymentStatus", order.PaymentStatus.ToString());
        parameters.Add("p_ProviderTransactionId", order.ProviderTransactionId);
        parameters.Add("p_ErrorMessage", order.ErrorMessage);

        await connection.ExecuteAsync("CALL sp_UpdateOrder(@p_Id, @p_PaymentStatus, @p_ProviderTransactionId, @p_ErrorMessage)", parameters);
    }
}

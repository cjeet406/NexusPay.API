using Moq;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using PaymentGateway.Application.Interfaces;
using PaymentGateway.Application.Services;
using PaymentGateway.Domain.Entities;
using PaymentGateway.Domain.Enums;
using Xunit;

namespace PaymentGateway.Tests;

public class PaymentServiceTests
{
    private readonly Mock<IOrderRepository> _orderRepositoryMock;
    private readonly Mock<ILogger<PaymentService>> _loggerMock;
    private readonly List<IPaymentStrategy> _strategies;

    public PaymentServiceTests()
    {
        _orderRepositoryMock = new Mock<IOrderRepository>();
        _loggerMock = new Mock<ILogger<PaymentService>>();
        _strategies = new List<IPaymentStrategy>();
    }

    [Fact]
    public async Task InitializePaymentAsync_ShouldReturnSuccess_WhenStrategySucceeds()
    {
        // Arrange
        var strategyMock = new Mock<IPaymentStrategy>();
        strategyMock.Setup(s => s.Provider).Returns(PaymentProvider.Stripe);
        strategyMock.Setup(s => s.InitializePaymentAsync(It.IsAny<Order>()))
            .ReturnsAsync(new PaymentInitializationResult(true, "pi_123", "secret_123", null));

        _strategies.Add(strategyMock.Object);

        var service = new PaymentService(_strategies, _orderRepositoryMock.Object, _loggerMock.Object);
        var request = new InitializePaymentRequest(100, "USD", PaymentProvider.Stripe, "App1");

        // Act
        var result = await service.InitializePaymentAsync(request);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.CheckoutToken.Should().Be("secret_123");
        _orderRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Order>()), Times.Once);
        _orderRepositoryMock.Verify(r => r.UpdateAsync(It.Is<Order>(o => o.ProviderTransactionId == "pi_123")), Times.Once);
    }

    [Fact]
    public async Task InitializePaymentAsync_ShouldThrowException_WhenProviderNotSupported()
    {
        // Arrange
        var service = new PaymentService(_strategies, _orderRepositoryMock.Object, _loggerMock.Object);
        var request = new InitializePaymentRequest(100, "USD", PaymentProvider.Stripe, "App1");

        // Act & Assert
        await Assert.ThrowsAsync<NotSupportedException>(() => service.InitializePaymentAsync(request));
    }

    [Fact]
    public async Task VerifyPaymentAsync_ShouldUpdateOrderToSuccess_WhenStrategySucceeds()
    {
        // Arrange
        var providerTransactionId = "pi_123";
        var order = new Order { Id = Guid.NewGuid(), ProviderTransactionId = providerTransactionId, PaymentStatus = PaymentStatus.Pending };

        var strategyMock = new Mock<IPaymentStrategy>();
        strategyMock.Setup(s => s.Provider).Returns(PaymentProvider.Stripe);
        strategyMock.Setup(s => s.VerifyPaymentAsync(It.IsAny<object>()))
            .ReturnsAsync(new PaymentVerificationResult(true, providerTransactionId, null));

        _strategies.Add(strategyMock.Object);
        _orderRepositoryMock.Setup(r => r.GetByProviderTransactionIdAsync(providerTransactionId)).ReturnsAsync(order);

        var service = new PaymentService(_strategies, _orderRepositoryMock.Object, _loggerMock.Object);

        // Act
        var result = await service.VerifyPaymentAsync(PaymentProvider.Stripe, providerTransactionId);

        // Assert
        result.IsSuccess.Should().BeTrue();
        order.PaymentStatus.Should().Be(PaymentStatus.Success);
        _orderRepositoryMock.Verify(r => r.UpdateAsync(order), Times.Once);
    }
}

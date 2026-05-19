using Microsoft.AspNetCore.Mvc;
using PaymentGateway.Application.Services;
using PaymentGateway.Domain.Enums;
using PaymentGateway.Infrastructure.PaymentStrategies;

namespace PaymentGateway.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentsController : ControllerBase
{
    private readonly PaymentService _paymentService;

    public PaymentsController(PaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    [HttpPost("initialize")]
    public async Task<IActionResult> Initialize([FromBody] InitializePaymentRequest request)
    {
        var result = await _paymentService.InitializePaymentAsync(request);
        if (result.IsSuccess)
        {
            return Ok(result);
        }
        return BadRequest(result);
    }

    [HttpPost("verify/stripe")]
    public async Task<IActionResult> VerifyStripe([FromBody] string paymentIntentId)
    {
        var result = await _paymentService.VerifyPaymentAsync(PaymentProvider.Stripe, paymentIntentId);
        if (result.IsSuccess) return Ok(result);
        return BadRequest(result);
    }

    [HttpPost("verify/razorpay")]
    public async Task<IActionResult> VerifyRazorpay([FromBody] RazorpayVerificationPayload payload)
    {
        var result = await _paymentService.VerifyPaymentAsync(PaymentProvider.Razorpay, payload);
        if (result.IsSuccess) return Ok(result);
        return BadRequest(result);
    }

    [HttpPost("verify/paypal")]
    public async Task<IActionResult> VerifyPayPal([FromBody] string orderId)
    {
        var result = await _paymentService.VerifyPaymentAsync(PaymentProvider.PayPal, orderId);
        if (result.IsSuccess) return Ok(result);
        return BadRequest(result);
    }
}

using Microsoft.AspNetCore.Mvc;
using PaymentService.Application.Payments.DTOs;
using PaymentService.Application.Payments.Services;

namespace PaymentService.Api.Controllers;

[ApiController]
[Route("api/payments")]
public sealed class PaymentsController(IPaymentService paymentService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PaymentResponse>> Process(
        ProcessPaymentRequest request,
        CancellationToken cancellationToken)
    {
        var outcome = await paymentService.ProcessAsync(request, cancellationToken);
        if (!outcome.Created)
        {
            return Ok(outcome.Payment);
        }

        return CreatedAtAction(
            nameof(GetById),
            new { paymentId = outcome.Payment.Id },
            outcome.Payment);
    }

    [HttpGet("{paymentId:guid}")]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PaymentResponse>> GetById(
        Guid paymentId,
        CancellationToken cancellationToken)
    {
        var payment = await paymentService.GetByIdAsync(paymentId, cancellationToken);
        return payment is null ? NotFound() : Ok(payment);
    }

    [HttpGet("order/{orderId:guid}")]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PaymentResponse>> GetByOrder(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        var payment = await paymentService.GetByOrderAsync(orderId, cancellationToken);
        return payment is null ? NotFound() : Ok(payment);
    }
}

using PaymentService.Application.Payments.DTOs;

namespace PaymentService.Application.Payments.Services;

public interface IPaymentService
{
    Task<ProcessPaymentOutcome> ProcessAsync(
        ProcessPaymentRequest request,
        CancellationToken cancellationToken);

    Task<PaymentResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<PaymentResponse?> GetByOrderAsync(Guid orderId, CancellationToken cancellationToken);
}

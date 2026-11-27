namespace OrderService.Application.Orders.Integrations;

public interface IPaymentClient
{
    Task<PaymentAttempt> ProcessAsync(
        ProcessPaymentCommand command,
        CancellationToken cancellationToken);

    Task<PaymentAttempt?> GetByOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken);
}

public sealed record ProcessPaymentCommand(
    Guid OrderId,
    decimal Amount,
    string PaymentMethod,
    string IdempotencyKey);

public sealed record PaymentAttempt(
    Guid Id,
    Guid OrderId,
    decimal Amount,
    string PaymentMethod,
    string Status,
    string? TransactionReference);

namespace OrderService.Application.Orders.Exceptions;

public sealed class DuplicateOrderIdempotencyKeyException(Exception innerException)
    : Exception("The idempotency key already exists.", innerException);

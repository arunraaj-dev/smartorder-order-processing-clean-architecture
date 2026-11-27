namespace OrderService.Application.Orders.Exceptions;

public enum OrderFailureCode
{
    InvalidRequest,
    IdempotencyKeyReused,
    CustomerNotFound,
    CustomerInactive,
    ProductNotFound,
    ProductInactive,
    InsufficientStock,
    PaymentFailed,
    OrderNotFound,
    OrderConflict,
    CompensationRequired
}

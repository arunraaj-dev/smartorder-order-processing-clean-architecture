namespace PaymentService.Application.Payments.Exceptions;

public enum PaymentFailureCode
{
    InvalidRequest,
    IdempotencyConflict,
    PaymentNotFound
}

namespace PaymentService.Application.Payments.Exceptions;

public sealed class DuplicatePaymentKeyException(Exception innerException)
    : Exception("The payment idempotency key already exists.", innerException);

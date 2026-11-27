namespace PaymentService.Application.Payments.Exceptions;

public sealed class PaymentException(PaymentFailureCode failureCode)
    : Exception(failureCode.ToString())
{
    public PaymentFailureCode FailureCode { get; } = failureCode;
}

namespace OrderService.Application.Orders.Exceptions;

public sealed class OrderBusinessException(
    OrderFailureCode failureCode,
    Exception? innerException = null)
    : Exception(failureCode.ToString(), innerException)
{
    public OrderFailureCode FailureCode { get; } = failureCode;
}

namespace OrderService.Application.Orders.Exceptions;

public sealed class OrderDependencyUnavailableException(
    string serviceName,
    Exception? innerException = null)
    : Exception("A required downstream service was unavailable.", innerException)
{
    public string ServiceName { get; } = serviceName;
}

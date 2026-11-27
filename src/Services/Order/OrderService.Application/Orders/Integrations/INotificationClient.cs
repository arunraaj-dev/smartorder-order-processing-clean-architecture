namespace OrderService.Application.Orders.Integrations;

public interface INotificationClient
{
    Task CreateOrderConfirmationAsync(
        Guid customerId,
        string recipientEmail,
        Guid orderId,
        string orderNumber,
        decimal totalAmount,
        CancellationToken cancellationToken);
}

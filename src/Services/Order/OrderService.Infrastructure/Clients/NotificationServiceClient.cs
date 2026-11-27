using System.Net.Http.Json;
using System.Text.Json;
using OrderService.Application.Orders.Exceptions;
using OrderService.Application.Orders.Integrations;

namespace OrderService.Infrastructure.Clients;

public sealed class NotificationServiceClient(HttpClient httpClient) : INotificationClient
{
    public async Task CreateOrderConfirmationAsync(
        Guid customerId,
        string recipientEmail,
        Guid orderId,
        string orderNumber,
        decimal totalAmount,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.PostAsJsonAsync(
                "api/notifications",
                new
                {
                    CustomerId = customerId,
                    OrderId = orderId,
                    NotificationType = "Email",
                    Recipient = recipientEmail,
                    Subject = $"Order {orderNumber} confirmed",
                    Message = $"Your order {orderNumber} has been confirmed. Total: {totalAmount:0.00}.",
                    IdempotencyKey = $"order-confirmation-{orderId:N}"
                },
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw new OrderDependencyUnavailableException("Notification Service");
            }

            var result = await response.Content.ReadFromJsonAsync<NotificationResponse>(
                cancellationToken);
            if (result is null || result.OrderId != orderId || result.Status != "Simulated")
            {
                throw new OrderDependencyUnavailableException("Notification Service");
            }
        }
        catch (HttpRequestException exception)
        {
            throw new OrderDependencyUnavailableException("Notification Service", exception);
        }
        catch (JsonException exception)
        {
            throw new OrderDependencyUnavailableException("Notification Service", exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new OrderDependencyUnavailableException("Notification Service", exception);
        }
    }

    private sealed record NotificationResponse(Guid Id, Guid OrderId, string Status);
}

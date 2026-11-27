using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using OrderService.Application.Orders.Exceptions;
using OrderService.Application.Orders.Integrations;

namespace OrderService.Infrastructure.Clients;

public sealed class PaymentServiceClient(HttpClient httpClient) : IPaymentClient
{
    public async Task<PaymentAttempt> ProcessAsync(
        ProcessPaymentCommand command,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.PostAsJsonAsync(
                "api/payments",
                new
                {
                    command.OrderId,
                    command.Amount,
                    command.PaymentMethod,
                    command.IdempotencyKey
                },
                cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode == HttpStatusCode.Conflict)
                {
                    throw new OrderBusinessException(OrderFailureCode.OrderConflict);
                }

                throw new OrderDependencyUnavailableException("Payment Service");
            }

            var result = await response.Content.ReadFromJsonAsync<PaymentResponse>(
                cancellationToken);
            return result is null
                ? throw new OrderDependencyUnavailableException("Payment Service")
                : new PaymentAttempt(
                    result.Id,
                    result.OrderId,
                    result.Amount,
                    result.PaymentMethod,
                    result.Status,
                    result.TransactionReference);
        }
        catch (HttpRequestException exception)
        {
            throw new OrderDependencyUnavailableException("Payment Service", exception);
        }
        catch (JsonException exception)
        {
            throw new OrderDependencyUnavailableException("Payment Service", exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new OrderDependencyUnavailableException("Payment Service", exception);
        }
    }

    public async Task<PaymentAttempt?> GetByOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync(
                $"api/payments/order/{orderId:D}",
                cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new OrderDependencyUnavailableException("Payment Service");
            }

            var result = await response.Content.ReadFromJsonAsync<PaymentResponse>(
                cancellationToken);
            return result is null
                ? throw new OrderDependencyUnavailableException("Payment Service")
                : new PaymentAttempt(
                    result.Id,
                    result.OrderId,
                    result.Amount,
                    result.PaymentMethod,
                    result.Status,
                    result.TransactionReference);
        }
        catch (HttpRequestException exception)
        {
            throw new OrderDependencyUnavailableException("Payment Service", exception);
        }
        catch (JsonException exception)
        {
            throw new OrderDependencyUnavailableException("Payment Service", exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new OrderDependencyUnavailableException("Payment Service", exception);
        }
    }

    private sealed record PaymentResponse(
        Guid Id,
        Guid OrderId,
        decimal Amount,
        string PaymentMethod,
        string Status,
        string? TransactionReference,
        DateTimeOffset CreatedAt,
        DateTimeOffset UpdatedAt);
}

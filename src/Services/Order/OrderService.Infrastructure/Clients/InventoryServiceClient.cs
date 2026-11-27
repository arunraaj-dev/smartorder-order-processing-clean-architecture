using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using OrderService.Application.Orders.Exceptions;
using OrderService.Application.Orders.Integrations;

namespace OrderService.Infrastructure.Clients;

public sealed class InventoryServiceClient(HttpClient httpClient) : IInventoryClient
{
    public async Task<InventoryReservation> ReserveAsync(
        ReserveInventoryCommand command,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.PostAsJsonAsync(
                "api/inventory/reservations",
                new
                {
                    command.OrderId,
                    command.ProductId,
                    command.Quantity,
                    command.ReservationId
                },
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                var code = await ReadProblemCodeAsync(response, cancellationToken);
                throw code switch
                {
                    "insufficient_stock" => new OrderBusinessException(
                        OrderFailureCode.InsufficientStock),
                    "product_inactive" => new OrderBusinessException(
                        OrderFailureCode.ProductInactive),
                    "product_not_found" => new OrderBusinessException(
                        OrderFailureCode.ProductNotFound),
                    _ => new OrderBusinessException(OrderFailureCode.OrderConflict)
                };
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                throw new OrderBusinessException(OrderFailureCode.ProductNotFound);
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new OrderDependencyUnavailableException("Product Service");
            }

            return await ReadReservationAsync(response, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            throw new OrderDependencyUnavailableException("Product Service", exception);
        }
        catch (JsonException exception)
        {
            throw new OrderDependencyUnavailableException("Product Service", exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new OrderDependencyUnavailableException("Product Service", exception);
        }
    }

    public async Task<InventoryReservation?> GetReservationAsync(
        Guid reservationId,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync(
                $"api/inventory/reservations/{reservationId:D}",
                cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new OrderDependencyUnavailableException("Product Service");
            }

            return await ReadReservationAsync(response, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            throw new OrderDependencyUnavailableException("Product Service", exception);
        }
        catch (JsonException exception)
        {
            throw new OrderDependencyUnavailableException("Product Service", exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new OrderDependencyUnavailableException("Product Service", exception);
        }
    }

    public Task<InventoryReservation> ReleaseAsync(
        Guid reservationId,
        CancellationToken cancellationToken)
    {
        return TransitionAsync(reservationId, "release", cancellationToken);
    }

    public Task<InventoryReservation> CommitAsync(
        Guid reservationId,
        CancellationToken cancellationToken)
    {
        return TransitionAsync(reservationId, "commit", cancellationToken);
    }

    private async Task<InventoryReservation> TransitionAsync(
        Guid reservationId,
        string operation,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.PostAsync(
                $"api/inventory/reservations/{reservationId:D}/{operation}",
                content: null,
                cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                throw new OrderBusinessException(OrderFailureCode.OrderConflict);
            }

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                throw new OrderBusinessException(OrderFailureCode.OrderConflict);
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new OrderDependencyUnavailableException("Product Service");
            }

            return await ReadReservationAsync(response, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            throw new OrderDependencyUnavailableException("Product Service", exception);
        }
        catch (JsonException exception)
        {
            throw new OrderDependencyUnavailableException("Product Service", exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new OrderDependencyUnavailableException("Product Service", exception);
        }
    }

    private static async Task<InventoryReservation> ReadReservationAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var reservation = await response.Content.ReadFromJsonAsync<ReservationResponse>(
            cancellationToken);
        return reservation is null
            ? throw new OrderDependencyUnavailableException("Product Service")
            : new InventoryReservation(
                reservation.ReservationId,
                reservation.OrderId,
                reservation.ProductId,
                reservation.Quantity,
                reservation.Status);
    }

    private static async Task<string?> ReadProblemCodeAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ProblemResponse>(
                cancellationToken);
            return problem?.Code;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record ReservationResponse(
        Guid ReservationId,
        Guid OrderId,
        Guid ProductId,
        int Quantity,
        string Status,
        DateTimeOffset CreatedAt,
        DateTimeOffset UpdatedAt);

    private sealed record ProblemResponse(string? Code);
}

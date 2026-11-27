using ProductSystem.Application.Inventory.DTOs;
using ProductSystem.Application.Inventory.Exceptions;
using ProductSystem.Application.Inventory.Repositories;

namespace ProductSystem.Application.Inventory.Services;

public sealed class InventoryService(IInventoryRepository inventoryRepository)
    : IInventoryService
{
    public Task<ProductAvailabilityResponse?> GetAvailabilityAsync(
        Guid productId,
        CancellationToken cancellationToken)
    {
        if (productId == Guid.Empty)
        {
            throw new InventoryException(InventoryFailureCode.InvalidRequest);
        }

        return inventoryRepository.GetAvailabilityAsync(productId, cancellationToken);
    }

    public Task<ReserveInventoryOutcome> ReserveAsync(
        ReserveInventoryRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.OrderId == Guid.Empty ||
            request.ProductId == Guid.Empty ||
            request.ReservationId == Guid.Empty ||
            request.Quantity is < 1 or > 100000)
        {
            throw new InventoryException(InventoryFailureCode.InvalidRequest);
        }

        return inventoryRepository.ReserveAsync(
            request.OrderId,
            request.ProductId,
            request.Quantity,
            request.ReservationId,
            cancellationToken);
    }

    public Task<InventoryReservationResponse?> GetReservationAsync(
        Guid reservationId,
        CancellationToken cancellationToken)
    {
        if (reservationId == Guid.Empty)
        {
            throw new InventoryException(InventoryFailureCode.InvalidRequest);
        }

        return inventoryRepository.GetReservationAsync(reservationId, cancellationToken);
    }

    public Task<InventoryReservationResponse> ReleaseAsync(
        Guid reservationId,
        CancellationToken cancellationToken)
    {
        if (reservationId == Guid.Empty)
        {
            throw new InventoryException(InventoryFailureCode.InvalidRequest);
        }

        return inventoryRepository.ReleaseAsync(reservationId, cancellationToken);
    }

    public Task<InventoryReservationResponse> CommitAsync(
        Guid reservationId,
        CancellationToken cancellationToken)
    {
        if (reservationId == Guid.Empty)
        {
            throw new InventoryException(InventoryFailureCode.InvalidRequest);
        }

        return inventoryRepository.CommitAsync(reservationId, cancellationToken);
    }
}

using ProductSystem.Application.Inventory.DTOs;

namespace ProductSystem.Application.Inventory.Repositories;

public interface IInventoryRepository
{
    Task<ProductAvailabilityResponse?> GetAvailabilityAsync(
        Guid productId,
        CancellationToken cancellationToken);

    Task<ReserveInventoryOutcome> ReserveAsync(
        Guid orderId,
        Guid productId,
        int quantity,
        Guid reservationId,
        CancellationToken cancellationToken);

    Task<InventoryReservationResponse?> GetReservationAsync(
        Guid reservationId,
        CancellationToken cancellationToken);

    Task<InventoryReservationResponse> ReleaseAsync(
        Guid reservationId,
        CancellationToken cancellationToken);

    Task<InventoryReservationResponse> CommitAsync(
        Guid reservationId,
        CancellationToken cancellationToken);
}

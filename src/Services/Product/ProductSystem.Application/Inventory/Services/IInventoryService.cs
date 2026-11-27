using ProductSystem.Application.Inventory.DTOs;

namespace ProductSystem.Application.Inventory.Services;

public interface IInventoryService
{
    Task<ProductAvailabilityResponse?> GetAvailabilityAsync(
        Guid productId,
        CancellationToken cancellationToken);

    Task<ReserveInventoryOutcome> ReserveAsync(
        ReserveInventoryRequest request,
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

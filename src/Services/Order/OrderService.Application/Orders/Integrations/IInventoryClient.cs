namespace OrderService.Application.Orders.Integrations;

public interface IInventoryClient
{
    Task<InventoryReservation> ReserveAsync(
        ReserveInventoryCommand command,
        CancellationToken cancellationToken);

    Task<InventoryReservation?> GetReservationAsync(
        Guid reservationId,
        CancellationToken cancellationToken);

    Task<InventoryReservation> ReleaseAsync(
        Guid reservationId,
        CancellationToken cancellationToken);

    Task<InventoryReservation> CommitAsync(
        Guid reservationId,
        CancellationToken cancellationToken);
}

public sealed record ReserveInventoryCommand(
    Guid OrderId,
    Guid ProductId,
    int Quantity,
    Guid ReservationId);

public sealed record InventoryReservation(
    Guid ReservationId,
    Guid OrderId,
    Guid ProductId,
    int Quantity,
    string Status);

namespace ProductSystem.Application.Inventory.DTOs;

/// <summary>Current state of an order's inventory reservation.</summary>
public sealed record InventoryReservationResponse(
    Guid ReservationId,
    Guid OrderId,
    Guid ProductId,
    int Quantity,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>Reservation result and whether the request created a new reservation.</summary>
public sealed record ReserveInventoryOutcome(
    InventoryReservationResponse Reservation,
    bool Created);

/// <summary>Current product availability and active status.</summary>
public sealed record ProductAvailabilityResponse(
    Guid ProductId,
    bool IsActive,
    int AvailableQuantity,
    int ReservedQuantity);

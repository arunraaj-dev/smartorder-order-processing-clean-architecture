using System.ComponentModel.DataAnnotations;

namespace ProductSystem.Application.Inventory.DTOs;

/// <summary>Request to reserve a product quantity for an order.</summary>
public sealed record ReserveInventoryRequest
{
    /// <summary>Order that owns this reservation.</summary>
    [Required]
    public required Guid OrderId { get; init; }

    /// <summary>Product whose stock is being reserved.</summary>
    [Required]
    public required Guid ProductId { get; init; }

    /// <summary>Positive number of units to reserve.</summary>
    [Range(1, 100000)]
    public required int Quantity { get; init; }

    /// <summary>Stable reservation identifier supplied by Order Service.</summary>
    [Required]
    public required Guid ReservationId { get; init; }
}

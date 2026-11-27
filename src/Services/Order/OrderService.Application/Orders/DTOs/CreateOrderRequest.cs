using System.ComponentModel.DataAnnotations;

namespace OrderService.Application.Orders.DTOs;

/// <summary>Payload for creating an order from active catalog products.</summary>
public sealed record CreateOrderRequest
{
    /// <summary>Customer placing the order.</summary>
    [Required]
    public required Guid CustomerId { get; init; }

    /// <summary>Products and quantities requested.</summary>
    [Required, MinLength(1), MaxLength(25)]
    public required IReadOnlyList<CreateOrderItemRequest> Items { get; init; }

    /// <summary>Payment method selected for later payment processing.</summary>
    [Required, MaxLength(40)]
    public required string PaymentMethod { get; init; }
}

/// <summary>One product and quantity in a create-order request.</summary>
public sealed record CreateOrderItemRequest
{
    /// <summary>Identifier of the product in Product Service.</summary>
    [Required]
    public required Guid ProductId { get; init; }

    /// <summary>Number of units to order.</summary>
    [Range(1, 100000)]
    public required int Quantity { get; init; }
}

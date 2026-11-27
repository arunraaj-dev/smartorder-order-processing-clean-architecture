namespace OrderService.Application.Orders.DTOs;

/// <summary>Order details with product and price snapshots.</summary>
public sealed record OrderResponse(
    Guid Id,
    string OrderNumber,
    Guid CustomerId,
    string Status,
    string PaymentStatus,
    string PaymentMethod,
    decimal TotalAmount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string? FailureCode,
    string NotificationStatus,
    IReadOnlyList<OrderItemResponse> Items);

/// <summary>Product and price snapshot for one order item.</summary>
public sealed record OrderItemResponse(
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);

/// <summary>Result of creating an order, including whether it was newly created.</summary>
public sealed record CreateOrderOutcome(OrderResponse Order, bool Created);

/// <summary>One order in a customer's paged order history.</summary>
public sealed record CustomerOrderSummaryResponse(
    Guid Id,
    string OrderNumber,
    string Status,
    string PaymentStatus,
    decimal TotalAmount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>A page of orders belonging to one customer.</summary>
public sealed record CustomerOrdersResponse(
    Guid CustomerId,
    int Page,
    int PageSize,
    int TotalCount,
    IReadOnlyList<CustomerOrderSummaryResponse> Items);

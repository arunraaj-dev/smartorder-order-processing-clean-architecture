using OrderService.Application.Orders.DTOs;

namespace OrderService.Application.Orders.Services;

public interface IOrderService
{
    Task<CreateOrderOutcome> CreateAsync(
        CreateOrderRequest request,
        string? idempotencyKey,
        CancellationToken cancellationToken);

    Task<OrderResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<CustomerOrdersResponse> GetByCustomerAsync(
        Guid customerId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<OrderResponse> CancelAsync(Guid orderId, CancellationToken cancellationToken);

    Task<OrderResponse> RecoverAsync(Guid orderId, CancellationToken cancellationToken);
}

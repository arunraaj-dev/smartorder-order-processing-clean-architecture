namespace OrderService.Domain.Entities;

public enum OrderStatus
{
    Pending,
    InventoryReserved,
    PaymentPending,
    Confirmed,
    Failed,
    Cancelled,
    CompensationRequired
}

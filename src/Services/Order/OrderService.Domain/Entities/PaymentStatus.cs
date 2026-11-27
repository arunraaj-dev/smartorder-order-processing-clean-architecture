namespace OrderService.Domain.Entities;

public enum PaymentStatus
{
    NotStarted,
    Pending,
    Successful,
    Failed,
    Refunded
}

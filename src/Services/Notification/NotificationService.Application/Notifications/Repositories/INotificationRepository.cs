using NotificationService.Domain.Entities;

namespace NotificationService.Application.Notifications.Repositories;

public interface INotificationRepository
{
    Task<Notification?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<Notification?> GetByIdempotencyKeyAsync(
        string idempotencyKey,
        CancellationToken cancellationToken);

    Task<(IReadOnlyList<Notification> Notifications, int TotalCount)> GetByOrderAsync(
        Guid orderId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task AddAsync(Notification notification, CancellationToken cancellationToken);
}

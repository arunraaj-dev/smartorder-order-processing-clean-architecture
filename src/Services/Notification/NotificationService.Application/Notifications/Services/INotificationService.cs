using NotificationService.Application.Notifications.DTOs;

namespace NotificationService.Application.Notifications.Services;

public interface INotificationService
{
    Task<CreateNotificationOutcome> CreateAsync(
        CreateNotificationRequest request,
        CancellationToken cancellationToken);

    Task<NotificationResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<OrderNotificationsResponse> GetByOrderAsync(
        Guid orderId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);
}

namespace NotificationService.Application.Notifications.DTOs;

/// <summary>Recorded notification and its simulated delivery status.</summary>
public sealed record NotificationResponse(
    Guid Id,
    Guid CustomerId,
    Guid OrderId,
    string NotificationType,
    string Recipient,
    string? Subject,
    string Message,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? SentAt);

/// <summary>Notification creation result and whether a record was created.</summary>
public sealed record CreateNotificationOutcome(
    NotificationResponse Notification,
    bool Created);

/// <summary>A page of notifications associated with an order.</summary>
public sealed record OrderNotificationsResponse(
    Guid OrderId,
    int Page,
    int PageSize,
    int TotalCount,
    IReadOnlyList<NotificationResponse> Items);

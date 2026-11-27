namespace NotificationService.Application.Notifications.Exceptions;

public enum NotificationFailureCode
{
    InvalidRequest,
    IdempotencyConflict,
    NotificationNotFound
}

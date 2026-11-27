namespace NotificationService.Application.Notifications.Exceptions;

public sealed class DuplicateNotificationKeyException(Exception innerException)
    : Exception("The notification idempotency key already exists.", innerException);

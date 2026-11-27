namespace NotificationService.Application.Notifications.Exceptions;

public sealed class NotificationException(NotificationFailureCode failureCode)
    : Exception(failureCode.ToString())
{
    public NotificationFailureCode FailureCode { get; } = failureCode;
}

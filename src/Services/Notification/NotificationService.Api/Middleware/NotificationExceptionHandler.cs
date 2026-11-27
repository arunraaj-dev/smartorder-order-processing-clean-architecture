using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using NotificationService.Application.Notifications.Exceptions;

namespace NotificationService.Api.Middleware;

internal sealed class NotificationExceptionHandler(
    ILogger<NotificationExceptionHandler> logger,
    IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not NotificationException notificationException)
        {
            return false;
        }

        var (statusCode, title, detail, code) = notificationException.FailureCode switch
        {
            NotificationFailureCode.InvalidRequest =>
                (400, "Invalid notification request", "The notification request is invalid.", "invalid_request"),
            NotificationFailureCode.IdempotencyConflict =>
                (409, "Notification idempotency conflict", "The notification key was used with a different request.", "idempotency_conflict"),
            NotificationFailureCode.NotificationNotFound =>
                (404, "Notification not found", "The specified notification does not exist.", "notification_not_found"),
            _ => (500, "Notification error", "The notification operation failed.", "notification_error")
        };

        logger.LogWarning(
            exception,
            "Notification operation rejected with code {FailureCode}.",
            code);
        httpContext.Response.StatusCode = statusCode;
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };
        problem.Extensions["code"] = code;
        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem
        });
        return true;
    }
}

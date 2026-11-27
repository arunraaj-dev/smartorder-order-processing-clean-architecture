using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PaymentService.Application.Payments.Exceptions;

namespace PaymentService.Api.Middleware;

internal sealed class PaymentExceptionHandler(
    ILogger<PaymentExceptionHandler> logger,
    IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not PaymentException paymentException)
        {
            return false;
        }

        var (statusCode, title, detail, code) = paymentException.FailureCode switch
        {
            PaymentFailureCode.InvalidRequest =>
                (400, "Invalid payment request", "The payment request is invalid.", "invalid_request"),
            PaymentFailureCode.IdempotencyConflict =>
                (409, "Payment idempotency conflict", "The payment key was used with a different request.", "idempotency_conflict"),
            PaymentFailureCode.PaymentNotFound =>
                (404, "Payment not found", "The specified payment does not exist.", "payment_not_found"),
            _ => (500, "Payment error", "The payment operation failed.", "payment_error")
        };

        logger.LogWarning(exception, "Payment operation rejected with code {FailureCode}.", code);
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

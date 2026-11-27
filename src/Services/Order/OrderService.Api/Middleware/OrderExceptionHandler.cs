using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using OrderService.Application.Orders.Exceptions;

namespace OrderService.Api.Middleware;

internal sealed class OrderExceptionHandler(
    ILogger<OrderExceptionHandler> logger,
    IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail, code) = exception switch
        {
            OrderBusinessException businessException => businessException.FailureCode switch
            {
                OrderFailureCode.InvalidRequest =>
                    (400, "Invalid order request", "The order request is invalid.", "invalid_request"),
                OrderFailureCode.IdempotencyKeyReused =>
                    (409, "Idempotency conflict", "The key was already used for a different order request.", "idempotency_conflict"),
                OrderFailureCode.CustomerNotFound =>
                    (404, "Customer not found", "The specified customer does not exist.", "customer_not_found"),
                OrderFailureCode.CustomerInactive =>
                    (409, "Customer inactive", "An inactive customer cannot place an order.", "customer_inactive"),
                OrderFailureCode.ProductNotFound =>
                    (404, "Product not found", "One or more specified products do not exist.", "product_not_found"),
                OrderFailureCode.ProductInactive =>
                    (409, "Product inactive", "An inactive product cannot be ordered.", "product_inactive"),
                OrderFailureCode.InsufficientStock =>
                    (409, "Insufficient stock", "One or more requested quantities are unavailable.", "insufficient_stock"),
                OrderFailureCode.PaymentFailed =>
                    (409, "Payment failed", "The simulated payment was declined.", "payment_failed"),
                OrderFailureCode.OrderNotFound =>
                    (404, "Order not found", "The specified order does not exist.", "order_not_found"),
                OrderFailureCode.OrderConflict =>
                    (409, "Order conflict", "The requested operation conflicts with the order workflow state.", "order_conflict"),
                OrderFailureCode.CompensationRequired =>
                    (503, "Order requires recovery", "A workflow step could not be completed or compensated. Use the recovery endpoint after dependencies are available.", "compensation_required"),
                _ => (0, string.Empty, string.Empty, string.Empty)
            },
            OrderDependencyUnavailableException dependencyException =>
                (503, "Service unavailable", "A required service could not complete the request.",
                    "dependency_unavailable"),
            _ => (0, string.Empty, string.Empty, string.Empty)
        };

        if (statusCode == 0)
        {
            return false;
        }

        if (exception is OrderDependencyUnavailableException dependencyFailure)
        {
            logger.LogWarning(
                exception,
                "Order request failed because {ServiceName} was unavailable.",
                dependencyFailure.ServiceName);
        }
        else
        {
            logger.LogWarning(
                "Order request rejected with code {FailureCode}.",
                code);
        }

        httpContext.Response.StatusCode = statusCode;
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };
        problem.Extensions["code"] = code;
        if (exception is OrderDependencyUnavailableException dependency)
        {
            problem.Extensions["dependency"] = dependency.ServiceName;
        }

        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem
        });
        return true;
    }
}

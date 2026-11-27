using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ProductSystem.Application.Inventory.Exceptions;

namespace ProductCrudApi.Middleware;

internal sealed class InventoryExceptionHandler(
    ILogger<InventoryExceptionHandler> logger,
    IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not InventoryException inventoryException)
        {
            return false;
        }

        var (statusCode, title, detail, code) = inventoryException.FailureCode switch
        {
            InventoryFailureCode.InvalidRequest =>
                (400, "Invalid inventory request", "The inventory request is invalid.", "invalid_request"),
            InventoryFailureCode.ProductNotFound =>
                (404, "Product not found", "The specified product does not exist.", "product_not_found"),
            InventoryFailureCode.ReservationNotFound =>
                (404, "Reservation not found", "The specified reservation does not exist.", "reservation_not_found"),
            InventoryFailureCode.ProductInactive =>
                (409, "Product inactive", "Inventory cannot be reserved for an inactive product.", "product_inactive"),
            InventoryFailureCode.InsufficientStock =>
                (409, "Insufficient stock", "The requested quantity is not available.", "insufficient_stock"),
            InventoryFailureCode.ReservationConflict =>
                (409, "Reservation conflict", "The reservation request conflicts with its current state.", "reservation_conflict"),
            _ => (500, "Inventory error", "The inventory operation failed.", "inventory_error")
        };

        logger.LogWarning(
            exception,
            "Inventory operation rejected with code {FailureCode}.",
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

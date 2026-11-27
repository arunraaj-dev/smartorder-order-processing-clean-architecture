using CustomerService.Application.Customers.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace CustomerService.Api.Middleware;

internal sealed class CustomerExceptionHandler(
    ILogger<CustomerExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not DuplicateCustomerEmailException)
        {
            return false;
        }

        logger.LogWarning("Rejected customer write because the email is already in use.");

        httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Customer email already exists",
                Detail = "A customer with this email address already exists.",
                Instance = httpContext.Request.Path
            },
            cancellationToken);

        return true;
    }
}

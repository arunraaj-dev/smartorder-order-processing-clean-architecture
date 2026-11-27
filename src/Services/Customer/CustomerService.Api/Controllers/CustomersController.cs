using System.ComponentModel.DataAnnotations;
using CustomerService.Application.Customers.DTOs;
using CustomerService.Application.Customers.Services;
using Microsoft.AspNetCore.Mvc;

namespace CustomerService.Api.Controllers;

[ApiController]
[Route("api/customers")]
public sealed class CustomersController(ICustomerService customerService)
    : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CustomerResponse>> Create(
        CreateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var customer = await customerService.CreateAsync(request, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = customer.Id },
            customer);
    }

    [HttpGet]
    [ProducesResponseType(typeof(CustomerSearchResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CustomerSearchResponse>> Search(
        CancellationToken cancellationToken,
        [FromQuery] string? search = null,
        [FromQuery, Range(1, 1_000_000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 25)
    {
        var customers = await customerService.SearchAsync(
            search,
            page,
            pageSize,
            cancellationToken);

        return Ok(customers);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var customer = await customerService.GetByIdAsync(id, cancellationToken);
        return customer is null ? NotFound() : Ok(customer);
    }

    [HttpGet("{id:guid}/eligibility")]
    [ProducesResponseType(typeof(CustomerEligibilityResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerEligibilityResponse>> GetEligibility(
        Guid id,
        CancellationToken cancellationToken)
    {
        var eligibility = await customerService.GetEligibilityAsync(id, cancellationToken);
        return eligibility is null ? NotFound() : Ok(eligibility);
    }

    [HttpGet("{id:guid}/notification-contact")]
    [ProducesResponseType(
        typeof(CustomerNotificationContactResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerNotificationContactResponse>> GetNotificationContact(
        Guid id,
        CancellationToken cancellationToken)
    {
        var contact = await customerService.GetNotificationContactAsync(
            id,
            cancellationToken);
        return contact is null ? NotFound() : Ok(contact);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CustomerResponse>> Update(
        Guid id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var customer = await customerService.UpdateAsync(id, request, cancellationToken);
        return customer is null ? NotFound() : Ok(customer);
    }

    [HttpPut("{id:guid}/activate")]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerResponse>> Activate(
        Guid id,
        CancellationToken cancellationToken)
    {
        var customer = await customerService.ActivateAsync(id, cancellationToken);
        return customer is null ? NotFound() : Ok(customer);
    }

    [HttpPut("{id:guid}/deactivate")]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerResponse>> Deactivate(
        Guid id,
        CancellationToken cancellationToken)
    {
        var customer = await customerService.DeactivateAsync(id, cancellationToken);
        return customer is null ? NotFound() : Ok(customer);
    }
}

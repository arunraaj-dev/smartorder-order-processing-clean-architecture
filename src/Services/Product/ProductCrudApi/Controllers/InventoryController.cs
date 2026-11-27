using Microsoft.AspNetCore.Mvc;
using ProductSystem.Application.Inventory.DTOs;
using ProductSystem.Application.Inventory.Services;

namespace ProductCrudApi.Controllers;

[ApiController]
[Route("api/inventory")]
public sealed class InventoryController(IInventoryService inventoryService)
    : ControllerBase
{
    [HttpGet("/api/products/{productId:guid}/availability")]
    [ProducesResponseType(typeof(ProductAvailabilityResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductAvailabilityResponse>> GetAvailability(
        Guid productId,
        CancellationToken cancellationToken)
    {
        var availability = await inventoryService.GetAvailabilityAsync(
            productId,
            cancellationToken);

        return availability is null ? NotFound() : Ok(availability);
    }

    [HttpPost("reservations")]
    [ProducesResponseType(typeof(InventoryReservationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(InventoryReservationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InventoryReservationResponse>> Reserve(
        ReserveInventoryRequest request,
        CancellationToken cancellationToken)
    {
        var outcome = await inventoryService.ReserveAsync(request, cancellationToken);
        if (!outcome.Created)
        {
            return Ok(outcome.Reservation);
        }

        return CreatedAtAction(
            nameof(GetReservation),
            new { reservationId = outcome.Reservation.ReservationId },
            outcome.Reservation);
    }

    [HttpGet("reservations/{reservationId:guid}")]
    [ProducesResponseType(typeof(InventoryReservationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InventoryReservationResponse>> GetReservation(
        Guid reservationId,
        CancellationToken cancellationToken)
    {
        var reservation = await inventoryService.GetReservationAsync(
            reservationId,
            cancellationToken);
        return reservation is null ? NotFound() : Ok(reservation);
    }

    [HttpPost("reservations/{reservationId:guid}/release")]
    [ProducesResponseType(typeof(InventoryReservationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InventoryReservationResponse>> Release(
        Guid reservationId,
        CancellationToken cancellationToken)
    {
        return Ok(await inventoryService.ReleaseAsync(reservationId, cancellationToken));
    }

    [HttpPost("reservations/{reservationId:guid}/commit")]
    [ProducesResponseType(typeof(InventoryReservationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InventoryReservationResponse>> Commit(
        Guid reservationId,
        CancellationToken cancellationToken)
    {
        return Ok(await inventoryService.CommitAsync(reservationId, cancellationToken));
    }
}

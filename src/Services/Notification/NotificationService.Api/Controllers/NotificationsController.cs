using Microsoft.AspNetCore.Mvc;
using NotificationService.Application.Notifications.DTOs;
using NotificationService.Application.Notifications.Services;

namespace NotificationService.Api.Controllers;

[ApiController]
[Route("api/notifications")]
public sealed class NotificationsController(INotificationService notificationService)
    : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(NotificationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(NotificationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<NotificationResponse>> Create(
        CreateNotificationRequest request,
        CancellationToken cancellationToken)
    {
        var outcome = await notificationService.CreateAsync(request, cancellationToken);
        if (!outcome.Created)
        {
            return Ok(outcome.Notification);
        }

        return CreatedAtAction(
            nameof(GetById),
            new { notificationId = outcome.Notification.Id },
            outcome.Notification);
    }

    [HttpGet("{notificationId:guid}")]
    [ProducesResponseType(typeof(NotificationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NotificationResponse>> GetById(
        Guid notificationId,
        CancellationToken cancellationToken)
    {
        var notification = await notificationService.GetByIdAsync(
            notificationId,
            cancellationToken);
        return notification is null ? NotFound() : Ok(notification);
    }

    [HttpGet("order/{orderId:guid}")]
    [ProducesResponseType(typeof(OrderNotificationsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<OrderNotificationsResponse>> GetByOrder(
        Guid orderId,
        CancellationToken cancellationToken,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25)
    {
        var notifications = await notificationService.GetByOrderAsync(
            orderId,
            page,
            pageSize,
            cancellationToken);
        return Ok(notifications);
    }
}

using System.ComponentModel.DataAnnotations;

namespace NotificationService.Application.Notifications.DTOs;

/// <summary>Request to record a simulated customer notification.</summary>
public sealed record CreateNotificationRequest
{
    /// <summary>Customer who should receive the notification.</summary>
    [Required]
    public required Guid CustomerId { get; init; }

    /// <summary>Order associated with the notification.</summary>
    [Required]
    public required Guid OrderId { get; init; }

    /// <summary>Notification channel: Email, SMS, or Push.</summary>
    [Required, MaxLength(20)]
    public required string NotificationType { get; init; }

    /// <summary>Destination address or device token.</summary>
    [Required, MaxLength(320)]
    public required string Recipient { get; init; }

    /// <summary>Optional message subject.</summary>
    [MaxLength(200)]
    public string? Subject { get; init; }

    /// <summary>Notification body.</summary>
    [Required, MaxLength(4000)]
    public required string Message { get; init; }

    /// <summary>Stable key used to safely retry this notification request.</summary>
    [Required, MaxLength(200)]
    public required string IdempotencyKey { get; init; }
}

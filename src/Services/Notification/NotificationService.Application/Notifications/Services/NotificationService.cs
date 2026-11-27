using System.Security.Cryptography;
using System.Text;
using NotificationService.Application.Notifications.DTOs;
using NotificationService.Application.Notifications.Exceptions;
using NotificationService.Application.Notifications.Repositories;
using NotificationService.Domain.Entities;

namespace NotificationService.Application.Notifications.Services;

public sealed class NotificationService(INotificationRepository repository)
    : INotificationService
{
    private static readonly string[] SupportedTypes = ["Email", "SMS", "Push"];

    public async Task<CreateNotificationOutcome> CreateAsync(
        CreateNotificationRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var type = SupportedTypes.FirstOrDefault(value =>
            string.Equals(value, request.NotificationType?.Trim(), StringComparison.OrdinalIgnoreCase));
        var idempotencyKey = request.IdempotencyKey?.Trim();
        var recipient = request.Recipient?.Trim();
        var message = request.Message?.Trim();

        if (request.CustomerId == Guid.Empty ||
            request.OrderId == Guid.Empty ||
            type is null ||
            string.IsNullOrWhiteSpace(recipient) ||
            recipient.Length > 320 ||
            string.IsNullOrWhiteSpace(message) ||
            message.Length > 4000 ||
            (request.Subject?.Length > 200) ||
            string.IsNullOrWhiteSpace(idempotencyKey) ||
            idempotencyKey.Length > 200 ||
            type == "Email" && !new System.ComponentModel.DataAnnotations.EmailAddressAttribute()
                .IsValid(recipient))
        {
            throw new NotificationException(NotificationFailureCode.InvalidRequest);
        }

        var subject = string.IsNullOrWhiteSpace(request.Subject) ? null : request.Subject.Trim();
        var fingerprint = Fingerprint(
            request.CustomerId,
            request.OrderId,
            type,
            recipient,
            subject,
            message);

        var existing = await repository.GetByIdempotencyKeyAsync(
            idempotencyKey,
            cancellationToken);
        if (existing is not null)
        {
            return ReplayOrReject(existing, fingerprint);
        }

        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            CustomerId = request.CustomerId,
            OrderId = request.OrderId,
            NotificationType = type,
            Recipient = recipient,
            Subject = subject,
            Message = message,
            Status = "Simulated",
            IdempotencyKey = idempotencyKey,
            RequestFingerprint = fingerprint,
            CreatedAt = DateTimeOffset.UtcNow,
            SentAt = null
        };

        try
        {
            await repository.AddAsync(notification, cancellationToken);
        }
        catch (DuplicateNotificationKeyException)
        {
            existing = await repository.GetByIdempotencyKeyAsync(
                idempotencyKey,
                cancellationToken);
            if (existing is null)
            {
                throw new NotificationException(NotificationFailureCode.IdempotencyConflict);
            }

            return ReplayOrReject(existing, fingerprint);
        }

        return new CreateNotificationOutcome(ToResponse(notification), Created: true);
    }

    public async Task<NotificationResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var notification = await repository.GetByIdAsync(id, cancellationToken);
        return notification is null ? null : ToResponse(notification);
    }

    public async Task<OrderNotificationsResponse> GetByOrderAsync(
        Guid orderId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        if (orderId == Guid.Empty || page < 1 || pageSize is < 1 or > 100)
        {
            throw new NotificationException(NotificationFailureCode.InvalidRequest);
        }

        var (items, totalCount) = await repository.GetByOrderAsync(
            orderId,
            page,
            pageSize,
            cancellationToken);
        return new OrderNotificationsResponse(
            orderId,
            page,
            pageSize,
            totalCount,
            items.Select(ToResponse).ToArray());
    }

    private static string Fingerprint(
        Guid customerId,
        Guid orderId,
        string type,
        string recipient,
        string? subject,
        string message)
    {
        var canonical = string.Join(
            "|",
            customerId.ToString("N"),
            orderId.ToString("N"),
            type,
            recipient,
            subject ?? string.Empty,
            message);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }

    private static CreateNotificationOutcome ReplayOrReject(
        Notification notification,
        string fingerprint)
    {
        if (!string.Equals(
                notification.RequestFingerprint,
                fingerprint,
                StringComparison.Ordinal))
        {
            throw new NotificationException(NotificationFailureCode.IdempotencyConflict);
        }

        return new CreateNotificationOutcome(ToResponse(notification), Created: false);
    }

    private static NotificationResponse ToResponse(Notification notification)
    {
        return new NotificationResponse(
            notification.Id,
            notification.CustomerId,
            notification.OrderId,
            notification.NotificationType,
            notification.Recipient,
            notification.Subject,
            notification.Message,
            notification.Status,
            notification.CreatedAt,
            notification.SentAt);
    }
}

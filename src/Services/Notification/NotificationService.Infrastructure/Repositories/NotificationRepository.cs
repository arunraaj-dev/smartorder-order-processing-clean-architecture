using Microsoft.EntityFrameworkCore;
using NotificationService.Application.Notifications.Exceptions;
using NotificationService.Application.Notifications.Repositories;
using NotificationService.Domain.Entities;
using NotificationService.Infrastructure.Persistence;

namespace NotificationService.Infrastructure.Repositories;

public sealed class NotificationRepository(NotificationDbContext dbContext)
    : INotificationRepository
{
    public Task<Notification?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        return dbContext.Notifications
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
    }

    public Task<Notification?> GetByIdempotencyKeyAsync(
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        return dbContext.Notifications
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.IdempotencyKey == idempotencyKey,
                cancellationToken);
    }

    public async Task<(IReadOnlyList<Notification> Notifications, int TotalCount)>
        GetByOrderAsync(
            Guid orderId,
            int page,
            int pageSize,
            CancellationToken cancellationToken)
    {
        var query = dbContext.Notifications
            .AsNoTracking()
            .Where(item => item.OrderId == orderId);
        var totalCount = await query.CountAsync(cancellationToken);
        var notifications = await query
            .OrderByDescending(item => item.CreatedAt)
            .ThenBy(item => item.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToArrayAsync(cancellationToken);

        return (notifications, totalCount);
    }

    public async Task AddAsync(
        Notification notification,
        CancellationToken cancellationToken)
    {
        dbContext.Notifications.Add(notification);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            if (exception.InnerException is Npgsql.PostgresException
                {
                    ConstraintName: "ux_notifications_idempotency_key"
                })
            {
                throw new DuplicateNotificationKeyException(exception);
            }

            throw;
        }
    }

    private static bool IsUniqueViolation(DbUpdateException exception)
    {
        return exception.InnerException is Npgsql.PostgresException
        {
            SqlState: Npgsql.PostgresErrorCodes.UniqueViolation
        };
    }
}

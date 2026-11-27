using Microsoft.EntityFrameworkCore;
using PaymentService.Application.Payments.Exceptions;
using PaymentService.Application.Payments.Repositories;
using PaymentService.Domain.Entities;
using PaymentService.Infrastructure.Persistence;

namespace PaymentService.Infrastructure.Repositories;

public sealed class PaymentRepository(PaymentDbContext dbContext) : IPaymentRepository
{
    public Task<Payment?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return dbContext.Payments
            .AsNoTracking()
            .SingleOrDefaultAsync(payment => payment.Id == id, cancellationToken);
    }

    public Task<Payment?> GetByIdempotencyKeyAsync(
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        return dbContext.Payments
            .AsNoTracking()
            .SingleOrDefaultAsync(
                payment => payment.IdempotencyKey == idempotencyKey,
                cancellationToken);
    }

    public Task<Payment?> GetLatestByOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        return dbContext.Payments
            .AsNoTracking()
            .Where(payment => payment.OrderId == orderId)
            .OrderByDescending(payment => payment.CreatedAt)
            .ThenByDescending(payment => payment.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AddAsync(Payment payment, CancellationToken cancellationToken)
    {
        dbContext.Payments.Add(payment);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            if (exception.InnerException is Npgsql.PostgresException
                {
                    ConstraintName: "ux_payments_idempotency_key"
                })
            {
                throw new DuplicatePaymentKeyException(exception);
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

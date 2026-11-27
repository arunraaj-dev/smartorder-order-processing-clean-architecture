using Microsoft.EntityFrameworkCore;
using ProductSystem.Application.Inventory.DTOs;
using ProductSystem.Application.Inventory.Exceptions;
using ProductSystem.Application.Inventory.Repositories;
using ProductSystem.Domain.Entities;
using ProductSystem.Infrastructure.Persistence;

namespace ProductSystem.Infrastructure.Repositories;

public sealed class InventoryRepository(ProductDbContext dbContext)
    : IInventoryRepository
{
    public async Task<ProductAvailabilityResponse?> GetAvailabilityAsync(
        Guid productId,
        CancellationToken cancellationToken)
    {
        return await dbContext.Products
            .AsNoTracking()
            .Where(product => product.Id == productId)
            .Select(product => new ProductAvailabilityResponse(
                product.Id,
                product.IsActive,
                product.StockQuantity,
                product.ReservedQuantity))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<ReserveInventoryOutcome> ReserveAsync(
        Guid orderId,
        Guid productId,
        int quantity,
        Guid reservationId,
        CancellationToken cancellationToken)
    {
        var existing = await dbContext.Set<InventoryReservation>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                reservation => reservation.ReservationId == reservationId,
                cancellationToken);
        if (existing is not null)
        {
            return new ReserveInventoryOutcome(
                EnsureSameReservation(existing, orderId, productId, quantity),
                Created: false);
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            cancellationToken);

        var affected = await dbContext.Products
            .Where(product =>
                product.Id == productId &&
                product.IsActive &&
                product.StockQuantity >= quantity)
            .ExecuteUpdateAsync(updates => updates
                .SetProperty(
                    product => product.StockQuantity,
                    product => product.StockQuantity - quantity)
                .SetProperty(
                    product => product.ReservedQuantity,
                    product => product.ReservedQuantity + quantity)
                .SetProperty(product => product.UpdatedAt, DateTimeOffset.UtcNow),
                cancellationToken);

        if (affected == 0)
        {
            var product = await dbContext.Products
                .AsNoTracking()
                .SingleOrDefaultAsync(item => item.Id == productId, cancellationToken);

            if (product is null)
            {
                throw new InventoryException(InventoryFailureCode.ProductNotFound);
            }

            if (!product.IsActive)
            {
                throw new InventoryException(InventoryFailureCode.ProductInactive);
            }

            throw new InventoryException(InventoryFailureCode.InsufficientStock);
        }

        var now = DateTimeOffset.UtcNow;
        var reservation = new InventoryReservation
        {
            ReservationId = reservationId,
            OrderId = orderId,
            ProductId = productId,
            Quantity = quantity,
            Status = InventoryReservationStatus.Reserved,
            CreatedAt = now,
            UpdatedAt = now
        };
        dbContext.Add(reservation);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new ReserveInventoryOutcome(ToResponse(reservation), Created: true);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            await transaction.RollbackAsync(cancellationToken);
            dbContext.Entry(reservation).State = EntityState.Detached;
            existing = await dbContext.Set<InventoryReservation>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    item => item.ReservationId == reservationId,
                    cancellationToken);
            if (existing is null)
            {
                throw new InventoryException(InventoryFailureCode.ReservationConflict);
            }

            return new ReserveInventoryOutcome(
                EnsureSameReservation(existing, orderId, productId, quantity),
                Created: false);
        }
    }

    public async Task<InventoryReservationResponse?> GetReservationAsync(
        Guid reservationId,
        CancellationToken cancellationToken)
    {
        var reservation = await dbContext.Set<InventoryReservation>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.ReservationId == reservationId,
                cancellationToken);

        return reservation is null ? null : ToResponse(reservation);
    }

    public Task<InventoryReservationResponse> ReleaseAsync(
        Guid reservationId,
        CancellationToken cancellationToken)
    {
        return TransitionAsync(
            reservationId,
            InventoryReservationStatus.Released,
            cancellationToken);
    }

    public Task<InventoryReservationResponse> CommitAsync(
        Guid reservationId,
        CancellationToken cancellationToken)
    {
        return TransitionAsync(
            reservationId,
            InventoryReservationStatus.Committed,
            cancellationToken);
    }

    private async Task<InventoryReservationResponse> TransitionAsync(
        Guid reservationId,
        InventoryReservationStatus targetStatus,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            cancellationToken);
        var reservation = await dbContext.Set<InventoryReservation>()
            .FromSqlInterpolated(
                $"SELECT * FROM inventory_reservations WHERE reservation_id = {reservationId} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);

        if (reservation is null)
        {
            throw new InventoryException(InventoryFailureCode.ReservationNotFound);
        }

        if (reservation.Status == targetStatus)
        {
            return ToResponse(reservation);
        }

        if (reservation.Status != InventoryReservationStatus.Reserved)
        {
            throw new InventoryException(InventoryFailureCode.ReservationConflict);
        }

        var productUpdate = dbContext.Products
            .Where(product => product.Id == reservation.ProductId);
        var now = DateTimeOffset.UtcNow;
        var affected = targetStatus == InventoryReservationStatus.Released
            ? await productUpdate
                .Where(product => product.ReservedQuantity >= reservation.Quantity)
                .ExecuteUpdateAsync(updates => updates
                    .SetProperty(
                        product => product.StockQuantity,
                        product => product.StockQuantity + reservation.Quantity)
                    .SetProperty(
                        product => product.ReservedQuantity,
                        product => product.ReservedQuantity - reservation.Quantity)
                    .SetProperty(product => product.UpdatedAt, now),
                    cancellationToken)
            : await productUpdate
                .Where(product => product.ReservedQuantity >= reservation.Quantity)
                .ExecuteUpdateAsync(updates => updates
                    .SetProperty(
                        product => product.ReservedQuantity,
                        product => product.ReservedQuantity - reservation.Quantity)
                    .SetProperty(product => product.UpdatedAt, now),
                    cancellationToken);

        if (affected != 1)
        {
            throw new InventoryException(InventoryFailureCode.ReservationConflict);
        }

        reservation.Status = targetStatus;
        reservation.UpdatedAt = now;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToResponse(reservation);
    }

    private static InventoryReservationResponse EnsureSameReservation(
        InventoryReservation reservation,
        Guid orderId,
        Guid productId,
        int quantity)
    {
        if (reservation.OrderId != orderId ||
            reservation.ProductId != productId ||
            reservation.Quantity != quantity)
        {
            throw new InventoryException(InventoryFailureCode.ReservationConflict);
        }

        return ToResponse(reservation);
    }

    private static InventoryReservationResponse ToResponse(
        InventoryReservation reservation)
    {
        return new InventoryReservationResponse(
            reservation.ReservationId,
            reservation.OrderId,
            reservation.ProductId,
            reservation.Quantity,
            reservation.Status.ToString(),
            reservation.CreatedAt,
            reservation.UpdatedAt);
    }

    private static bool IsUniqueViolation(DbUpdateException exception)
    {
        return exception.InnerException is Npgsql.PostgresException
        {
            SqlState: Npgsql.PostgresErrorCodes.UniqueViolation
        };
    }
}

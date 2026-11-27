
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ProductSystem.Application.Products.Repositories;
using ProductSystem.Application.Inventory.Exceptions;
using ProductSystem.Domain.Entities;
using ProductSystem.Infrastructure.Persistence;

namespace ProductSystem.Infrastructure.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly ProductDbContext _dbContext;

    public ProductRepository(ProductDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(
        Product product,
        CancellationToken cancellationToken = default)
    {
        await _dbContext.Products.AddAsync(product, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Product>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Products
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<Product?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(
                product => product.Id == id,
                cancellationToken);
    }

    public async Task UpdateAsync(
        Product product,
        CancellationToken cancellationToken = default)
    {
        _dbContext.Attach(product);
        var entry = _dbContext.Entry(product);
        entry.Property(item => item.Name).IsModified = true;
        entry.Property(item => item.Description).IsModified = true;
        entry.Property(item => item.Price).IsModified = true;
        entry.Property(item => item.StockQuantity).IsModified = true;
        entry.Property(item => item.IsActive).IsModified = true;
        entry.Property(item => item.UpdatedAt).IsModified = true;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .FirstOrDefaultAsync(
                product => product.Id == id,
                cancellationToken);

        if (product is null)
        {
            return false;
        }

        if (await _dbContext.Set<InventoryReservation>()
                .AnyAsync(item => item.ProductId == id, cancellationToken))
        {
            throw new InventoryException(InventoryFailureCode.ReservationConflict);
        }

        _dbContext.Products.Remove(product);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}

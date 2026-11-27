namespace OrderService.Application.Orders.Integrations;

public interface IProductCatalogClient
{
    Task<ProductSnapshot?> GetProductAsync(
        Guid productId,
        CancellationToken cancellationToken);
}

public sealed record ProductSnapshot(
    Guid Id,
    string Name,
    decimal Price,
    bool IsActive);

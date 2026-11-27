using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using OrderService.Application.Orders.Exceptions;
using OrderService.Application.Orders.Integrations;

namespace OrderService.Infrastructure.Clients;

public sealed class ProductCatalogClient(HttpClient httpClient)
    : IProductCatalogClient
{
    public async Task<ProductSnapshot?> GetProductAsync(
        Guid productId,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync(
                $"api/Products/{productId:D}",
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new OrderDependencyUnavailableException("Product Service");
            }

            var product = await response.Content.ReadFromJsonAsync<ProductResponse>(
                cancellationToken);
            if (product is null)
            {
                throw new OrderDependencyUnavailableException("Product Service");
            }

            return new ProductSnapshot(
                product.Id,
                product.Name,
                product.Price,
                product.IsActive);
        }
        catch (HttpRequestException exception)
        {
            throw new OrderDependencyUnavailableException("Product Service", exception);
        }
        catch (JsonException exception)
        {
            throw new OrderDependencyUnavailableException("Product Service", exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new OrderDependencyUnavailableException("Product Service", exception);
        }
    }

    private sealed record ProductResponse(
        Guid Id,
        string Name,
        decimal Price,
        bool IsActive);
}

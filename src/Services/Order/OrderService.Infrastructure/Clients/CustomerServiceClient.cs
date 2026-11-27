using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using OrderService.Application.Orders.Exceptions;
using OrderService.Application.Orders.Integrations;

namespace OrderService.Infrastructure.Clients;

public sealed class CustomerServiceClient(HttpClient httpClient)
    : ICustomerEligibilityClient
{
    public async Task<CustomerEligibility?> GetEligibilityAsync(
        Guid customerId,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync(
                $"api/customers/{customerId:D}/eligibility",
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new OrderDependencyUnavailableException("Customer Service");
            }

            var result = await response.Content.ReadFromJsonAsync<CustomerEligibility>(
                cancellationToken);
            return result ?? throw new OrderDependencyUnavailableException(
                "Customer Service");
        }
        catch (HttpRequestException exception)
        {
            throw new OrderDependencyUnavailableException("Customer Service", exception);
        }
        catch (JsonException exception)
        {
            throw new OrderDependencyUnavailableException("Customer Service", exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new OrderDependencyUnavailableException("Customer Service", exception);
        }
    }

    public async Task<CustomerNotificationContact?> GetNotificationContactAsync(
        Guid customerId,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync(
                $"api/customers/{customerId:D}/notification-contact",
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new OrderDependencyUnavailableException("Customer Service");
            }

            var contact = await response.Content.ReadFromJsonAsync<CustomerContactResponse>(
                cancellationToken);
            return contact is null
                ? throw new OrderDependencyUnavailableException("Customer Service")
                : new CustomerNotificationContact(contact.CustomerId, contact.Email);
        }
        catch (HttpRequestException exception)
        {
            throw new OrderDependencyUnavailableException("Customer Service", exception);
        }
        catch (JsonException exception)
        {
            throw new OrderDependencyUnavailableException("Customer Service", exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new OrderDependencyUnavailableException("Customer Service", exception);
        }
    }

    private sealed record CustomerContactResponse(Guid CustomerId, string Email);
}

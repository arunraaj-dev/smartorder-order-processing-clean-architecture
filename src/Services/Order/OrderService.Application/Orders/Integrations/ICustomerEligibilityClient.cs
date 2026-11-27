namespace OrderService.Application.Orders.Integrations;

public interface ICustomerEligibilityClient
{
    Task<CustomerEligibility?> GetEligibilityAsync(
        Guid customerId,
        CancellationToken cancellationToken);

    Task<CustomerNotificationContact?> GetNotificationContactAsync(
        Guid customerId,
        CancellationToken cancellationToken);
}

public sealed record CustomerEligibility(Guid CustomerId, bool IsActive);

public sealed record CustomerNotificationContact(Guid CustomerId, string Email);

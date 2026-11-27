using CustomerService.Application.Customers.DTOs;

namespace CustomerService.Application.Customers.Services;

public interface ICustomerService
{
    Task<CustomerResponse> CreateAsync(
        CreateCustomerRequest request,
        CancellationToken cancellationToken = default);

    Task<CustomerSearchResponse> SearchAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<CustomerResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<CustomerEligibilityResponse?> GetEligibilityAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<CustomerNotificationContactResponse?> GetNotificationContactAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<CustomerResponse?> UpdateAsync(
        Guid id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken = default);

    Task<CustomerResponse?> ActivateAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<CustomerResponse?> DeactivateAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}

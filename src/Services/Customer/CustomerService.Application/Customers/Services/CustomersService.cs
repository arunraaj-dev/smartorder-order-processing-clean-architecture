using System;
using System.Linq;
using CustomerService.Application.Customers.DTOs;
using CustomerService.Application.Customers.Exceptions;
using CustomerService.Application.Customers.Repositories;
using CustomerService.Domain.Entities;

namespace CustomerService.Application.Customers.Services;

public sealed class CustomersService(ICustomerRepository customerRepository)
    : ICustomerService
{
    public async Task<CustomerResponse> CreateAsync(
        CreateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = NormalizeEmail(request.Email);

        if (await customerRepository.GetByEmailAsync(email, cancellationToken) is not null)
        {
            throw new DuplicateCustomerEmailException();
        }

        var now = DateTimeOffset.UtcNow;
        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            PhoneNumber = NormalizePhoneNumber(request.PhoneNumber),
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };

        await customerRepository.AddAsync(customer, cancellationToken);
        return ToResponse(customer);
    }

    public async Task<CustomerSearchResponse> SearchAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var (customers, totalCount) = await customerRepository.SearchAsync(
            search,
            page,
            pageSize,
            cancellationToken);

        return new CustomerSearchResponse(
            customers.Select(ToResponse).ToArray(),
            page,
            pageSize,
            totalCount);
    }

    public async Task<CustomerResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var customer = await customerRepository.GetByIdAsync(id, cancellationToken);
        return customer is null ? null : ToResponse(customer);
    }

    public async Task<CustomerEligibilityResponse?> GetEligibilityAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var customer = await customerRepository.GetByIdAsync(id, cancellationToken);
        return customer is null
            ? null
            : new CustomerEligibilityResponse(customer.Id, customer.IsActive);
    }

    public async Task<CustomerNotificationContactResponse?> GetNotificationContactAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var customer = await customerRepository.GetByIdAsync(id, cancellationToken);
        return customer is null
            ? null
            : new CustomerNotificationContactResponse(customer.Id, customer.Email);
    }

    public async Task<CustomerResponse?> UpdateAsync(
        Guid id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        var customer = await customerRepository.GetByIdAsync(id, cancellationToken);

        if (customer is null)
        {
            return null;
        }

        var email = NormalizeEmail(request.Email);
        var existingEmail = await customerRepository.GetByEmailAsync(email, cancellationToken);

        if (existingEmail is not null && existingEmail.Id != id)
        {
            throw new DuplicateCustomerEmailException();
        }

        customer.FirstName = request.FirstName.Trim();
        customer.LastName = request.LastName.Trim();
        customer.Email = email;
        customer.PhoneNumber = NormalizePhoneNumber(request.PhoneNumber);
        customer.UpdatedAt = DateTimeOffset.UtcNow;

        await customerRepository.UpdateAsync(customer, cancellationToken);
        return ToResponse(customer);
    }

    public Task<CustomerResponse?> ActivateAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return SetActiveAsync(id, isActive: true, cancellationToken);
    }

    public Task<CustomerResponse?> DeactivateAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return SetActiveAsync(id, isActive: false, cancellationToken);
    }

    private async Task<CustomerResponse?> SetActiveAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken)
    {
        var customer = await customerRepository.GetByIdAsync(id, cancellationToken);

        if (customer is null)
        {
            return null;
        }

        if (customer.IsActive != isActive)
        {
            customer.IsActive = isActive;
            customer.UpdatedAt = DateTimeOffset.UtcNow;
            await customerRepository.UpdateAsync(customer, cancellationToken);
        }

        return ToResponse(customer);
    }

    private static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }

    private static string? NormalizePhoneNumber(string? phoneNumber)
    {
        return string.IsNullOrWhiteSpace(phoneNumber)
            ? null
            : phoneNumber.Trim();
    }

    private static CustomerResponse ToResponse(Customer customer)
    {
        return new CustomerResponse(
            customer.Id,
            customer.FirstName,
            customer.LastName,
            customer.Email,
            customer.PhoneNumber,
            customer.IsActive,
            customer.CreatedAt,
            customer.UpdatedAt);
    }
}

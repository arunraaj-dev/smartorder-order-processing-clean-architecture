namespace CustomerService.Application.Customers.DTOs;

/// <summary>Customer profile data returned by the Customer API.</summary>
public sealed record CustomerResponse(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

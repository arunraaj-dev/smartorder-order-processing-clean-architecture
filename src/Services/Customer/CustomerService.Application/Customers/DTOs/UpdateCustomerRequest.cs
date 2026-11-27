using System.ComponentModel.DataAnnotations;

namespace CustomerService.Application.Customers.DTOs;

/// <summary>Payload for updating a customer's profile details.</summary>
public sealed record UpdateCustomerRequest
{
    /// <summary>The customer's first name.</summary>
    [Required, StringLength(100)]
    public required string FirstName { get; init; }

    /// <summary>The customer's last name.</summary>
    [Required, StringLength(100)]
    public required string LastName { get; init; }

    /// <summary>The customer's unique email address.</summary>
    [Required, EmailAddress, StringLength(254)]
    public required string Email { get; init; }

    /// <summary>An optional contact phone number.</summary>
    [StringLength(32)]
    public string? PhoneNumber { get; init; }
}

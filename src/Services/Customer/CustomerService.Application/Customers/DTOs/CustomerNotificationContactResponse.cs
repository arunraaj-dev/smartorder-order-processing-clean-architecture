namespace CustomerService.Application.Customers.DTOs;

/// <summary>Minimal customer contact details used for order notifications.</summary>
public sealed record CustomerNotificationContactResponse(Guid CustomerId, string Email);

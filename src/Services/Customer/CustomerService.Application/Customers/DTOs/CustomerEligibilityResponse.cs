namespace CustomerService.Application.Customers.DTOs;

/// <summary>Minimal customer status returned to internal order workflows.</summary>
public sealed record CustomerEligibilityResponse(Guid CustomerId, bool IsActive);

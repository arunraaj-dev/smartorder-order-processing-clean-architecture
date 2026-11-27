namespace CustomerService.Application.Customers.DTOs;

/// <summary>A page of customer profiles matching a search.</summary>
public sealed record CustomerSearchResponse(
    IReadOnlyList<CustomerResponse> Items,
    int Page,
    int PageSize,
    int TotalCount);

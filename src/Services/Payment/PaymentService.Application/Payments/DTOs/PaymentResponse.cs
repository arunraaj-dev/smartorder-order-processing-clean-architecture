namespace PaymentService.Application.Payments.DTOs;

/// <summary>Result and status of a simulated payment attempt.</summary>
public sealed record PaymentResponse(
    Guid Id,
    Guid OrderId,
    decimal Amount,
    string PaymentMethod,
    string Status,
    string? TransactionReference,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>Payment creation result and whether a new attempt was created.</summary>
public sealed record ProcessPaymentOutcome(PaymentResponse Payment, bool Created);

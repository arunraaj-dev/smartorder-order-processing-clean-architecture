using System.ComponentModel.DataAnnotations;

namespace PaymentService.Application.Payments.DTOs;

/// <summary>Request to process one simulated payment for an order.</summary>
public sealed record ProcessPaymentRequest
{
    /// <summary>Order being paid.</summary>
    [Required]
    public required Guid OrderId { get; init; }

    /// <summary>Server-calculated order amount.</summary>
    [Range(typeof(decimal), "0.01", "9999999999999999.99")]
    public required decimal Amount { get; init; }

    /// <summary>Supported training payment method.</summary>
    [Required, MaxLength(40)]
    public required string PaymentMethod { get; init; }

    /// <summary>Stable key used to safely retry this payment attempt.</summary>
    [Required, MaxLength(200)]
    public required string IdempotencyKey { get; init; }
}

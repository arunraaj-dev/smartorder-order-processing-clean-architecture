using System.Security.Cryptography;
using System.Text;
using PaymentService.Application.Payments.DTOs;
using PaymentService.Application.Payments.Exceptions;
using PaymentService.Application.Payments.Repositories;
using PaymentService.Domain.Entities;

namespace PaymentService.Application.Payments.Services;

public enum PaymentSimulationOutcome
{
    Successful,
    Failed
}

public sealed class PaymentService(
    IPaymentRepository paymentRepository,
    PaymentSimulationOutcome simulationOutcome) : IPaymentService
{
    private static readonly string[] SupportedMethods =
        ["Card", "UPI", "NetBanking", "Cash"];

    public async Task<ProcessPaymentOutcome> ProcessAsync(
        ProcessPaymentRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var idempotencyKey = request.IdempotencyKey?.Trim();
        var paymentMethod = SupportedMethods.FirstOrDefault(method =>
            string.Equals(method, request.PaymentMethod?.Trim(), StringComparison.OrdinalIgnoreCase));

        if (request.OrderId == Guid.Empty ||
            request.Amount <= 0m ||
            request.Amount > 9999999999999999.99m ||
            string.IsNullOrWhiteSpace(idempotencyKey) ||
            idempotencyKey.Length > 200 ||
            paymentMethod is null)
        {
            throw new PaymentException(PaymentFailureCode.InvalidRequest);
        }

        var fingerprint = Fingerprint(request.OrderId, request.Amount, paymentMethod);
        var existing = await paymentRepository.GetByIdempotencyKeyAsync(
            idempotencyKey,
            cancellationToken);
        if (existing is not null)
        {
            return ReplayOrReject(existing, fingerprint);
        }

        var now = DateTimeOffset.UtcNow;
        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            OrderId = request.OrderId,
            Amount = decimal.Round(request.Amount, 2, MidpointRounding.AwayFromZero),
            PaymentMethod = paymentMethod,
            Status = simulationOutcome == PaymentSimulationOutcome.Successful
                ? PaymentStatus.Successful
                : PaymentStatus.Failed,
            TransactionReference = simulationOutcome == PaymentSimulationOutcome.Successful
                ? $"SIM-{Guid.NewGuid():N}".ToUpperInvariant()
                : null,
            IdempotencyKey = idempotencyKey,
            RequestFingerprint = fingerprint,
            CreatedAt = now,
            UpdatedAt = now
        };

        try
        {
            await paymentRepository.AddAsync(payment, cancellationToken);
        }
        catch (DuplicatePaymentKeyException)
        {
            existing = await paymentRepository.GetByIdempotencyKeyAsync(
                idempotencyKey,
                cancellationToken);
            if (existing is null)
            {
                throw new PaymentException(PaymentFailureCode.IdempotencyConflict);
            }

            return ReplayOrReject(existing, fingerprint);
        }

        return new ProcessPaymentOutcome(ToResponse(payment), Created: true);
    }

    public async Task<PaymentResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var payment = await paymentRepository.GetByIdAsync(id, cancellationToken);
        return payment is null ? null : ToResponse(payment);
    }

    public async Task<PaymentResponse?> GetByOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        if (orderId == Guid.Empty)
        {
            throw new PaymentException(PaymentFailureCode.InvalidRequest);
        }

        var payment = await paymentRepository.GetLatestByOrderAsync(
            orderId,
            cancellationToken);
        return payment is null ? null : ToResponse(payment);
    }

    private static string Fingerprint(Guid orderId, decimal amount, string paymentMethod)
    {
        var canonical = $"{orderId:N}|{amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}|{paymentMethod}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }

    private static ProcessPaymentOutcome ReplayOrReject(Payment payment, string fingerprint)
    {
        if (!string.Equals(payment.RequestFingerprint, fingerprint, StringComparison.Ordinal))
        {
            throw new PaymentException(PaymentFailureCode.IdempotencyConflict);
        }

        return new ProcessPaymentOutcome(ToResponse(payment), Created: false);
    }

    private static PaymentResponse ToResponse(Payment payment)
    {
        return new PaymentResponse(
            payment.Id,
            payment.OrderId,
            payment.Amount,
            payment.PaymentMethod,
            payment.Status.ToString(),
            payment.TransactionReference,
            payment.CreatedAt,
            payment.UpdatedAt);
    }
}

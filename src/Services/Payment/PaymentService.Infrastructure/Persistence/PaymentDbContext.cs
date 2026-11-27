using Microsoft.EntityFrameworkCore;
using PaymentService.Domain.Entities;

namespace PaymentService.Infrastructure.Persistence;

public sealed class PaymentDbContext(DbContextOptions<PaymentDbContext> options)
    : DbContext(options)
{
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable("payments", table =>
                table.HasCheckConstraint("ck_payments_amount_positive", "amount > 0"));
            entity.HasKey(payment => payment.Id);
            entity.Property(payment => payment.Id).HasColumnName("payment_id");
            entity.Property(payment => payment.OrderId).HasColumnName("order_id");
            entity.Property(payment => payment.Amount)
                .HasColumnName("amount")
                .HasPrecision(18, 2);
            entity.Property(payment => payment.PaymentMethod)
                .HasColumnName("payment_method")
                .HasMaxLength(40)
                .IsRequired();
            entity.Property(payment => payment.Status)
                .HasColumnName("payment_status")
                .HasConversion<string>()
                .HasMaxLength(20);
            entity.Property(payment => payment.TransactionReference)
                .HasColumnName("transaction_reference")
                .HasMaxLength(80);
            entity.Property(payment => payment.IdempotencyKey)
                .HasColumnName("idempotency_key")
                .HasMaxLength(200)
                .IsRequired();
            entity.Property(payment => payment.RequestFingerprint)
                .HasColumnName("request_fingerprint")
                .HasMaxLength(64)
                .IsRequired();
            entity.Property(payment => payment.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("timestamp with time zone");
            entity.Property(payment => payment.UpdatedAt)
                .HasColumnName("updated_at")
                .HasColumnType("timestamp with time zone");
            entity.HasIndex(payment => payment.OrderId)
                .HasDatabaseName("ix_payments_order_id");
            entity.HasIndex(payment => payment.IdempotencyKey)
                .IsUnique()
                .HasDatabaseName("ux_payments_idempotency_key");
            entity.HasIndex(payment => payment.TransactionReference)
                .IsUnique()
                .HasDatabaseName("ux_payments_transaction_reference");
        });
    }
}

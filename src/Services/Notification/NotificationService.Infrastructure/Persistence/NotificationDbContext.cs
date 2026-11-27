using Microsoft.EntityFrameworkCore;
using NotificationService.Domain.Entities;

namespace NotificationService.Infrastructure.Persistence;

public sealed class NotificationDbContext(
    DbContextOptions<NotificationDbContext> options) : DbContext(options)
{
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Notification>(entity =>
        {
            entity.ToTable("notifications");
            entity.HasKey(notification => notification.Id);
            entity.Property(notification => notification.Id).HasColumnName("notification_id");
            entity.Property(notification => notification.CustomerId).HasColumnName("customer_id");
            entity.Property(notification => notification.OrderId).HasColumnName("order_id");
            entity.Property(notification => notification.NotificationType)
                .HasColumnName("notification_type")
                .HasMaxLength(20)
                .IsRequired();
            entity.Property(notification => notification.Recipient)
                .HasColumnName("recipient")
                .HasMaxLength(320)
                .IsRequired();
            entity.Property(notification => notification.Subject)
                .HasColumnName("subject")
                .HasMaxLength(200);
            entity.Property(notification => notification.Message)
                .HasColumnName("message")
                .HasMaxLength(4000)
                .IsRequired();
            entity.Property(notification => notification.Status)
                .HasColumnName("status")
                .HasMaxLength(20)
                .IsRequired();
            entity.Property(notification => notification.IdempotencyKey)
                .HasColumnName("idempotency_key")
                .HasMaxLength(200)
                .IsRequired();
            entity.Property(notification => notification.RequestFingerprint)
                .HasColumnName("request_fingerprint")
                .HasMaxLength(64)
                .IsRequired();
            entity.Property(notification => notification.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("timestamp with time zone");
            entity.Property(notification => notification.SentAt)
                .HasColumnName("sent_at")
                .HasColumnType("timestamp with time zone");
            entity.HasIndex(notification => notification.OrderId)
                .HasDatabaseName("ix_notifications_order_id");
            entity.HasIndex(notification => notification.IdempotencyKey)
                .IsUnique()
                .HasDatabaseName("ux_notifications_idempotency_key");
        });
    }
}

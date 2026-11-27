using Microsoft.EntityFrameworkCore;
using OrderService.Domain.Entities;

namespace OrderService.Infrastructure.Persistence;

public sealed class OrderDbContext(DbContextOptions<OrderDbContext> options)
    : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("orders", table =>
                table.HasCheckConstraint(
                    "ck_orders_total_amount_nonnegative",
                    "total_amount >= 0"));
            entity.HasKey(order => order.Id);
            entity.Property(order => order.Id).HasColumnName("id");
            entity.Property(order => order.OrderNumber)
                .HasColumnName("order_number")
                .HasMaxLength(40)
                .IsRequired();
            entity.Property(order => order.CustomerId).HasColumnName("customer_id");
            entity.Property(order => order.PaymentMethod)
                .HasColumnName("payment_method")
                .HasMaxLength(40)
                .IsRequired();
            entity.Property(order => order.Status)
                .HasColumnName("status")
                .HasConversion<string>()
                .HasMaxLength(30);
            entity.Property(order => order.PaymentStatus)
                .HasColumnName("payment_status")
                .HasConversion<string>()
                .HasMaxLength(30);
            entity.Property(order => order.TotalAmount)
                .HasColumnName("total_amount")
                .HasPrecision(18, 2);
            entity.Property(order => order.IdempotencyKey)
                .HasColumnName("idempotency_key")
                .HasMaxLength(200)
                .IsRequired();
            entity.Property(order => order.RequestFingerprint)
                .HasColumnName("request_fingerprint")
                .HasMaxLength(64)
                .IsRequired();
            entity.Property(order => order.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("timestamp with time zone");
            entity.Property(order => order.UpdatedAt)
                .HasColumnName("updated_at")
                .HasColumnType("timestamp with time zone");
            entity.Property(order => order.FailureCode)
                .HasColumnName("failure_code")
                .HasMaxLength(100);
            entity.Property(order => order.NotificationStatus)
                .HasColumnName("notification_status")
                .HasMaxLength(30)
                .IsRequired();

            entity.HasIndex(order => order.IdempotencyKey)
                .IsUnique()
                .HasDatabaseName("ux_orders_idempotency_key");
            entity.HasIndex(order => new { order.CustomerId, order.CreatedAt })
                .HasDatabaseName("ix_orders_customer_created_at");
            entity.HasIndex(order => order.OrderNumber)
                .IsUnique()
                .HasDatabaseName("ux_orders_order_number");
            entity.HasMany(order => order.Items)
                .WithOne(item => item.Order)
                .HasForeignKey(item => item.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.ToTable("order_items", table =>
                table.HasCheckConstraint(
                    "ck_order_items_quantity_positive",
                    "quantity > 0"));
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).HasColumnName("id");
            entity.Property(item => item.OrderId).HasColumnName("order_id");
            entity.Property(item => item.ProductId).HasColumnName("product_id");
            entity.Property(item => item.ProductName)
                .HasColumnName("product_name")
                .HasMaxLength(200)
                .IsRequired();
            entity.Property(item => item.UnitPrice)
                .HasColumnName("unit_price")
                .HasPrecision(18, 2);
            entity.Property(item => item.Quantity).HasColumnName("quantity");
            entity.Property(item => item.LineTotal)
                .HasColumnName("line_total")
                .HasPrecision(18, 2);
            entity.Property(item => item.ReservationId).HasColumnName("reservation_id");
            entity.HasIndex(item => item.ReservationId)
                .IsUnique()
                .HasDatabaseName("ux_order_items_reservation_id");
        });
    }
}

using Microsoft.EntityFrameworkCore;
using ProductSystem.Domain.Entities;

namespace ProductSystem.Infrastructure.Persistence;

public class ProductDbContext(DbContextOptions<ProductDbContext> options)
    : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products", table =>
            {
                table.HasCheckConstraint(
                    "ck_products_available_quantity_nonnegative",
                    "\"available_quantity\" >= 0");
                table.HasCheckConstraint(
                    "ck_products_reserved_quantity_nonnegative",
                    "\"reserved_quantity\" >= 0");
            });

            entity.HasKey(product => product.Id);

            entity.Property(product => product.Name)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(product => product.Description)
                .IsRequired()
                .HasMaxLength(2000);

            entity.Property(product => product.Price)
                .HasPrecision(11, 2);

            entity.Property(product => product.StockQuantity)
                .HasColumnName("available_quantity")
                .HasDefaultValue(0)
                .IsRequired();

            entity.Property(product => product.ReservedQuantity)
                .HasColumnName("reserved_quantity")
                .HasDefaultValue(0)
                .IsRequired();

            entity.Property(product => product.IsActive)
                .IsRequired();

            entity.Property(product => product.CreatedAt)
                .IsRequired();

            entity.Property(product => product.UpdatedAt)
                .IsRequired();

            entity.HasMany(product => product.Reservations)
                .WithOne(reservation => reservation.Product)
                .HasForeignKey(reservation => reservation.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<InventoryReservation>(entity =>
        {
            entity.ToTable("inventory_reservations", table =>
            {
                table.HasCheckConstraint(
                    "ck_inventory_reservations_quantity_positive",
                    "quantity > 0");
                table.HasCheckConstraint(
                    "ck_inventory_reservations_status_valid",
                    "status IN ('Reserved', 'Committed', 'Released')");
            });
            entity.HasKey(reservation => reservation.ReservationId);
            entity.Property(reservation => reservation.ReservationId)
                .HasColumnName("reservation_id");
            entity.Property(reservation => reservation.OrderId)
                .HasColumnName("order_id");
            entity.Property(reservation => reservation.ProductId)
                .HasColumnName("product_id");
            entity.Property(reservation => reservation.Quantity)
                .HasColumnName("quantity");
            entity.Property(reservation => reservation.Status)
                .HasColumnName("status")
                .HasConversion<string>()
                .HasMaxLength(20);
            entity.Property(reservation => reservation.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("timestamp with time zone");
            entity.Property(reservation => reservation.UpdatedAt)
                .HasColumnName("updated_at")
                .HasColumnType("timestamp with time zone");
            entity.HasIndex(reservation => reservation.OrderId)
                .HasDatabaseName("ix_inventory_reservations_order_id");
        });
    }
}

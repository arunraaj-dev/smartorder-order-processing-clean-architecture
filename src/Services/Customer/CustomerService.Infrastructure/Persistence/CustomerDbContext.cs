using CustomerService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CustomerService.Infrastructure.Persistence;

public class CustomerDbContext(DbContextOptions<CustomerDbContext> options)
    : DbContext(options)
{
    public const string EmailUniqueIndexName = "IX_Customers_Email";

    public DbSet<Customer> Customers => Set<Customer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.ToTable("Customers");

            entity.HasKey(customer => customer.Id);

            entity.Property(customer => customer.FirstName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(customer => customer.LastName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(customer => customer.Email)
                .IsRequired()
                .HasMaxLength(254);

            entity.HasIndex(customer => customer.Email)
                .IsUnique()
                .HasDatabaseName(EmailUniqueIndexName);

            entity.Property(customer => customer.PhoneNumber)
                .HasMaxLength(32);

            entity.Property(customer => customer.IsActive)
                .IsRequired();

            entity.Property(customer => customer.CreatedAt)
                .IsRequired();

            entity.Property(customer => customer.UpdatedAt)
                .IsRequired();
        });
    }
}

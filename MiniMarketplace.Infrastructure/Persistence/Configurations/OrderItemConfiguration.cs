using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using MiniMarketplace.Domain.Entities;

namespace MiniMarketplace.Infrastructure.Persistence.Configurations;

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        // Primary key with auto-increment
        builder.HasKey(oi => oi.Id);
        builder.Property(oi => oi.Id)
               .ValueGeneratedOnAdd();

        // Quantity required
        builder.Property(oi => oi.Quantity)
               .IsRequired();

        // UnitPrice required with precision
        builder.Property(oi => oi.UnitPrice)
               .HasColumnType("decimal(18,2)")
               .IsRequired();

        // Relationship: OrderItem -> Order
        builder.HasOne(oi => oi.Order)
               .WithMany(o => o.Items)
               .HasForeignKey(oi => oi.OrderId)
               .OnDelete(DeleteBehavior.Cascade);

        // Relationship: OrderItem -> Product
        builder.HasOne(oi => oi.Product)
               .WithMany() // assuming Product does not have a collection of OrderItems
               .HasForeignKey(oi => oi.ProductId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}

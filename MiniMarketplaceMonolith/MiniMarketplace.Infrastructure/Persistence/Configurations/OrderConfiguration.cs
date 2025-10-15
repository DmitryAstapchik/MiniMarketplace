using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniMarketplace.Domain.Entities;
using MiniMarketplace.Domain.Enums;

namespace MiniMarketplace.Infrastructure.Persistence.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        // Primary key with auto-increment
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id)
               .ValueGeneratedOnAdd();

        // Total amount required and with precision
        builder.Property(o => o.TotalAmount)
               .HasColumnType("decimal(18,2)")
               .IsRequired();

        // Status stored as string with default value
        builder.Property(o => o.Status)
               .HasConversion<string>()
               .HasMaxLength(20)
               .IsRequired()
               .HasDefaultValue(OrderStatus.Pending);

        // Relationship: Order -> User
        builder.HasOne(o => o.User)
               .WithMany() // assuming User does not have a collection of Orders
               .HasForeignKey(o => o.UserId)
               .OnDelete(DeleteBehavior.Cascade);

        // Relationship: Order -> OrderItems
        builder.HasMany(o => o.Items)
               .WithOne(i => i.Order)
               .HasForeignKey(i => i.OrderId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}

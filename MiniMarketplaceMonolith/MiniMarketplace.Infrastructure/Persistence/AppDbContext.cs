using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniMarketplace.Domain.Entities;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace MiniMarketplace.Infrastructure;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options) { }

    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(u => u.Id);
            entity.Property(u => u.Id).ValueGeneratedOnAdd();
            entity.Property(u => u.Email).IsRequired().HasMaxLength(255);
            entity.Property(u => u.PasswordHash).IsRequired().HasMaxLength(255);
            entity.Property(u => u.Role).IsRequired().HasMaxLength(20);
        });

        modelBuilder.Entity<User>().HasData(
            new User { Id = 1, Email = "user1@test.com", PasswordHash = "hashedpwd1", Role = "customer" },
            new User { Id = 2, Email = "user2@test.com", PasswordHash = "hashedpwd2", Role = "seller" },
            new User { Id = 3, Email = "user3@test.com", PasswordHash = "hashedpwd3", Role = "admin" }
        );

    }
}

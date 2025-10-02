using Microsoft.EntityFrameworkCore;
using MiniMarketplace.Domain.Entities;
using MiniMarketplace.Infrastructure.Persistence.Configurations;

namespace MiniMarketplace.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new UserConfiguration());
        modelBuilder.ApplyConfiguration(new ProductConfiguration());
    }
}

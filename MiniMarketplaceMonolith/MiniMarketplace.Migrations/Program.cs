using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MiniMarketplace.Infrastructure;

Host.CreateDefaultBuilder(args)
    .ConfigureServices((context, services) =>
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql("Host=localhost;Port=5432;Database=devdb;Username=devuser;Password=devpass",
            b => b.MigrationsAssembly("MiniMarketplace.Migrations")));
    })
    .Build()
    .Services
    .GetRequiredService<AppDbContext>()
    .Database
    .Migrate();

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using MiniMarketplace.Domain.Interfaces;
using MiniMarketplace.Infrastructure.Persistence;
using MiniMarketplace.Infrastructure.Persistence.Seeders;
using MiniMarketplace.Infrastructure.Repositories;

var webApiPath = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "MiniMarketplace.Api");
var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";

using var host = Host.CreateDefaultBuilder(args)
    .ConfigureAppConfiguration((hostingContext, config) =>
    {
        config.SetBasePath(webApiPath);
        config.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
        config.AddJsonFile($"appsettings.{environment}.json", optional: true, reloadOnChange: true);
        config.AddEnvironmentVariables();
    })
    .ConfigureServices((context, services) =>
    {
        var connectionString = context.Configuration.GetConnectionString("DefaultConnection");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString,
                b => b.MigrationsAssembly("MiniMarketplace.Migrations")));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IOrderItemRepository, OrderItemRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
    })
    .Build();

using var scope = host.Services.CreateScope();

var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
await dbContext.Database.MigrateAsync();
Console.WriteLine("Database migrations completed.");

var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
var productRepository = scope.ServiceProvider.GetRequiredService<IProductRepository>();
var orderRepository = scope.ServiceProvider.GetRequiredService<IOrderRepository>();
var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

var usersFilePath = Path.Combine(AppContext.BaseDirectory, "Seeds", "users.json");
var productsFilePath = Path.Combine(AppContext.BaseDirectory, "Seeds", "products.json");
var ordersFilePath = Path.Combine(AppContext.BaseDirectory, "Seeds", "orders.json");
var orderItemsFilePath = Path.Combine(AppContext.BaseDirectory, "Seeds", "orderItems.json");

try
{
    if (environment == "Development")
    {
        await unitOfWork.BeginTransactionAsync(default);

        await UserSeeder.SeedAsync(userRepository, unitOfWork, usersFilePath);
        await ProductSeeder.SeedAsync(productRepository, userRepository, unitOfWork, productsFilePath);
        await OrderSeeder.SeedAsync(userRepository, orderRepository, productRepository, unitOfWork, ordersFilePath, orderItemsFilePath);

        await unitOfWork.CommitTransactionAsync(default);
        Console.WriteLine("Database seedings completed.");
    }
}
catch (Exception)
{
    await unitOfWork.RollbackTransactionAsync(default);
    throw;
}

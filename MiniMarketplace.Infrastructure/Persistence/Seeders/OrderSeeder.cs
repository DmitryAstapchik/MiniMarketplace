using Microsoft.EntityFrameworkCore;
using MiniMarketplace.Domain.Entities;
using MiniMarketplace.Domain.Interfaces;
using MiniMarketplace.Infrastructure.Persistence.SeedModels;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MiniMarketplace.Infrastructure.Persistence.Seeders;

public static class OrderSeeder
{
    private static readonly JsonSerializerOptions options = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters =
        {
            new JsonStringEnumConverter()
        }
    };

    public static async Task SeedAsync(
        IUserRepository userRepository,
        IOrderRepository orderRepository,
        IProductRepository productRepository,
        IUnitOfWork unitOfWork,
        string ordersFilePath,
        string orderItemsFilePath)
    {
        if ((await orderRepository.FindAsync(o => true, default)).Any()) return;

        var ordersJson = await File.ReadAllTextAsync(ordersFilePath);
        var ordersSeed = JsonSerializer.Deserialize<List<OrderSeed>>(ordersJson, options) ?? [];

        var itemsJson = await File.ReadAllTextAsync(orderItemsFilePath);
        var itemsSeed = JsonSerializer.Deserialize<List<OrderItemSeed>>(itemsJson, options) ?? [];

        var usersDict = await userRepository
            .GetQueryable()
            .ToDictionaryAsync(u => u.Id);

        var productsDict = await productRepository
            .GetQueryable()
            .ToDictionaryAsync(p => p.Id);

        foreach (var o in ordersSeed)
        {
            if (!usersDict.TryGetValue(o.UserId, out var user))
            {
                Console.WriteLine($"User with id {o.UserId} not found. Skipping order {o.Id}.");
                continue;
            }

            var order = new Order
            {
                Id = o.Id,
                UserId = user.Id,
                TotalAmount = o.TotalAmount,
                Status = o.Status
            };

            user.Orders.Add(order);

            foreach (var i in itemsSeed.Where(x => x.OrderId == o.Id))
            {
                if (!productsDict.TryGetValue(i.ProductId, out var product))
                {
                    Console.WriteLine($"Product with id {i.ProductId} not found. Skipping order item {i.Id}.");
                    continue;
                }

                var item = new OrderItem
                {
                    Id = i.Id,
                    OrderId = order.Id,
                    ProductId = product.Id,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice
                };

                order.Items.Add(item);
            }

            await orderRepository.AddAsync(order, default);
        }

        await unitOfWork.SaveChangesAsync(default);

        // Reset the identity sequence
        await unitOfWork.ExecuteSqlRawAsync(@"
            SELECT setval(
                pg_get_serial_sequence('""Orders""', 'Id'),
                (SELECT COALESCE(MAX(""Id""), 0) FROM ""Orders""),
                true
            );
        ", default);

        await unitOfWork.ExecuteSqlRawAsync(@"
           SELECT setval(
                pg_get_serial_sequence('""OrderItems""', 'Id'),
                (SELECT COALESCE(MAX(""Id""), 0) FROM ""OrderItems""),
                true
            );
        ", default);
    }
}

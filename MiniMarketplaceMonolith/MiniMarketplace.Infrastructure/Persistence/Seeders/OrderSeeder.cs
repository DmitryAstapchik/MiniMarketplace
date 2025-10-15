using Microsoft.Extensions.Options;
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

    public static async Task SeedAsync(IUnitOfWork unitOfWork, string ordersFilePath, string orderItemsFilePath)
    {
        if ((await unitOfWork.Orders.FindAsync(o => true)).Any()) return;

        var ordersJson = await File.ReadAllTextAsync(ordersFilePath);
        var ordersSeed = JsonSerializer.Deserialize<List<OrderSeed>>(ordersJson, options);
        if (ordersSeed == null || ordersSeed.Count == 0) return;

        var orders = new List<Order>();
        foreach (var o in ordersSeed)
        {
            var user = await unitOfWork.Users.GetByIdAsync(o.UserId);
            if (user is null)
            {
                Console.WriteLine($"User with id {o.UserId} not found. Skipping order {o.Id}.");
                continue;
            }

            var order = new Order
            {
                Id = o.Id,
                UserId = user.Id,
                User = user,
                TotalAmount = o.TotalAmount,
                Status = o.Status,
                Items = []
            };

            orders.Add(order);
            await unitOfWork.Orders.AddAsync(order);
        }

        await unitOfWork.SaveChangesAsync();

        var itemsJson = await File.ReadAllTextAsync(orderItemsFilePath);
        var itemsSeed = JsonSerializer.Deserialize<List<OrderItemSeed>>(itemsJson, options);
        if (itemsSeed == null || itemsSeed.Count == 0) return;

        foreach (var i in itemsSeed)
        {
            var order = await unitOfWork.Orders.GetByIdAsync(i.OrderId);
            var product = await unitOfWork.Products.GetByIdAsync(i.ProductId);

            if (order is null)
            {
                Console.WriteLine($"Order with id {i.OrderId} not found. Skipping order item {i.Id}.");
                continue;
            }

            if (product is null)
            {
                Console.WriteLine($"Product with id {i.ProductId} not found. Skipping order item {i.Id}.");
                continue;
            }

            var item = new OrderItem
            {
                Id = i.Id,
                OrderId = order.Id,
                Order = order,
                ProductId = product.Id,
                Product = product,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            };

            await unitOfWork.OrderItems.AddAsync(item);
        }

        await unitOfWork.SaveChangesAsync();
    }
}

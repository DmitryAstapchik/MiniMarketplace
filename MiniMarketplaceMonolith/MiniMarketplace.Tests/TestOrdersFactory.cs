using MiniMarketplace.Domain.Entities;
using MiniMarketplace.Domain.Enums;

namespace MiniMarketplace.Tests;

public static class TestOrdersFactory
{
    public static IQueryable<Order> GetTestOrders()
    {
        var user1 = new User { Id = 1, Name = "Alice Tester", Email = "alice@example.com", PasswordHash = "pwd_hash_alice" };
        var user2 = new User { Id = 2, Name = "Bob Tester", Email = "bob@example.com", PasswordHash = "pwd_hash_bob" };
        var seller1 = new User { Id = 3, Name = "Carol Seller", Email = "carol@sellers.com", PasswordHash = "pwd_hash_carol", Role = UserRole.Seller };

        var product1 = new Product { Id = 1, Name = "Widget A", Description = "Basic widget A", Price = 50m, Stock = 100, SellerId = seller1.Id, Seller = seller1 };
        var product2 = new Product { Id = 2, Name = "Widget B", Description = "Basic widget B", Price = 50m, Stock = 100, SellerId = seller1.Id, Seller = seller1 };
        var product3 = new Product { Id = 3, Name = "Widget C", Description = "Basic widget C", Price = 50m, Stock = 100, SellerId = seller1.Id, Seller = seller1 };

        var orders = new List<Order>
        {
            new() {
                Id = 1,
                UserId = user1.Id,
                User = user1,
                Status = OrderStatus.Pending,
                TotalAmount = 150m,
                Items =
                [
                    new OrderItem
                    {
                        Id = 1,
                        OrderId = 1,
                        ProductId = product1.Id,
                        Product = product1,
                        Quantity = 3,
                        UnitPrice = product1.Price
                    }
                ]
            },
            new() {
                Id = 2,
                UserId = user1.Id,
                User = user1,
                Status = OrderStatus.Delivered,
                TotalAmount = 200m,
                Items =
                [
                    new OrderItem
                    {
                        Id = 2,
                        OrderId = 2,
                        ProductId = product2.Id,
                        Product = product2,
                        Quantity = 4,
                        UnitPrice = product2.Price
                    }
                ]
            },
            new() {
                Id = 3,
                UserId = user2.Id,
                User = user2,
                Status = OrderStatus.Pending,
                TotalAmount = 300m,
                Items =
                [
                    new OrderItem
                    {
                        Id = 3,
                        OrderId = 3,
                        ProductId = product3.Id,
                        Product = product3,
                        Quantity = 6,
                        UnitPrice = product3.Price
                    }
                ]
            }
        };

        foreach (var order in orders)
        {
            foreach (var item in order.Items)
            {
                item.Order = order;
            }
        }

        return orders.AsQueryable();
    }

    public static User GetTestUser()
    {
        return new User
        {
            Id = 1,
            Email = "testuser@example.com",
            Name = "TestUser",
            Role = UserRole.Customer,
            PasswordHash = "hashedpassword",
            Orders = []
        };
    }

    public static Order GetTestOrder(OrderStatus orderStatus)
    {
        return new Order
        {
            Id = 1,
            UserId = 1,
            Status = orderStatus,
            TotalAmount = 100m,
            Items = []
        };
    }
}

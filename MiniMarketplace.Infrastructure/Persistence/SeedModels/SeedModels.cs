using MiniMarketplace.Domain.Enums;

namespace MiniMarketplace.Infrastructure.Persistence.SeedModels;

public class UserSeed
{
    public int Id { get; set; }
    public required string Email { get; set; }
    public required string Password { get; set; }
    public required string Name { get; set; }
    public UserRole Role { get; set; } = UserRole.Customer;
}

public class ProductSeed
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Description { get; set; }
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public int SellerId { get; set; }
    public bool OnSale { get; set; }
}

public class OrderSeed
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public decimal TotalAmount { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
}

public class OrderItemSeed
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

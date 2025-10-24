using MiniMarketplace.Domain.Enums;

namespace MiniMarketplace.Domain.Entities;

public class Order : BaseEntity
{
    public int UserId { get; set; }
    public User? User { get; set; }
    public decimal TotalAmount { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public ICollection<OrderItem> Items { get; set; } = [];
}

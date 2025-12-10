using MiniMarketplace.Domain.Enums;

namespace MiniMarketplace.Api.DTOs.Orders;

public class OrderResponse
{
    public int OrderId { get; set; }
    public int UserId { get; set; }
    public required string UserEmail { get; set; }
    public required string UserName { get; set; }
    public decimal TotalAmount { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public required IEnumerable<OrderItemResponse> Items { get; set; }
}

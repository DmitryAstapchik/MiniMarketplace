namespace MiniMarketplace.Api.DTOs.Orders;

public class OrderRequest
{
    public required IEnumerable<OrderItemRequest> Items { get; set; }
}

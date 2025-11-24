namespace MiniMarketplace.Api.DTOs.Orders;

public class OrderItemResponse
{
    public int ProductId { get; set; }
    public required string ProductName { get; set; }
    public required string SellerName { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

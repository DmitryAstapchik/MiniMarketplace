using MiniMarketplace.Api.DTOs.Orders;

namespace MiniMarketplace.Api.Services;

public interface IOrderService
{
    Task<IEnumerable<OrderResponse>> GetOrdersByUserIdAsync(int userId);
    Task<OrderResponse?> GetOrderByIdAsync(int orderId);
}

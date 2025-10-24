using MiniMarketplace.Api.DTOs.Orders;
using static MiniMarketplace.Api.Services.OrderService;

namespace MiniMarketplace.Api.Services;

public interface IOrderService
{
    Task<IEnumerable<OrderResponse>> GetOrdersByUserIdAsync(int userId, CancellationToken cancellationToken);
    Task<OrderResponse?> GetOrderByIdAsync(int orderId, CancellationToken cancellationToken);
    Task<OrderCancelResult> CancelOrderAsync(int orderId, int currentUserId, CancellationToken cancellationToken);
    Task<OrderResponse?> CreateOrderAsync(OrderRequest request, int currentUserId, CancellationToken cancellationToken);
}

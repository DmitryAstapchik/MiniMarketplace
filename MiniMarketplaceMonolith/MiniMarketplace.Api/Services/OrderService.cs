using Microsoft.EntityFrameworkCore;

using MiniMarketplace.Api.DTOs.Orders;
using MiniMarketplace.Api.Mappers;
using MiniMarketplace.Domain.Interfaces;

namespace MiniMarketplace.Api.Services;

public class OrderService(IOrderRepository orderRepository) : IOrderService
{
    public async Task<IEnumerable<OrderResponse>> GetOrdersByUserIdAsync(int userId)
    {
        return await orderRepository
            .GetQueryable()
            .Where(o => o.UserId == userId)
            .Select(OrderMapper.ToDtoExpression)
            .ToListAsync();
    }

    public async Task<OrderResponse?> GetOrderByIdAsync(int orderId)
    {
        return await orderRepository
            .GetQueryable()
            .Where(o => o.Id == orderId)
            .Select(OrderMapper.ToDtoExpression)
            .SingleOrDefaultAsync();
    }
}

using Microsoft.EntityFrameworkCore;
using MiniMarketplace.Api.DTOs.Orders;
using MiniMarketplace.Api.Mappers;
using MiniMarketplace.Domain.Enums;
using MiniMarketplace.Domain.Interfaces;
using System.Security.Claims;

namespace MiniMarketplace.Api.Services;

public class OrderService(
    IOrderRepository orderRepository,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IHttpContextAccessor httpContextAccessor) : IOrderService
{
    public enum OrderCancelResult
    {
        Success,
        NotFound,
        AlreadyCancelled,
        AlreadyCompleted,
        Forbidden,
        Error,
    }

    public async Task<IEnumerable<OrderResponse>> GetOrdersByUserIdAsync(int userId, CancellationToken cancellationToken)
    {
        return await orderRepository
            .GetQueryable()
            .Where(o => o.UserId == userId)
            .Select(OrderMapper.ToDtoExpression)
            .ToListAsync(cancellationToken: cancellationToken);
    }

    public async Task<OrderResponse?> GetOrderByIdAsync(int orderId, CancellationToken cancellationToken)
    {
        return await orderRepository
            .GetQueryable()
            .Where(o => o.Id == orderId)
            .Select(OrderMapper.ToDtoExpression)
            .SingleOrDefaultAsync(cancellationToken: cancellationToken);
    }

    public async Task<OrderCancelResult> CancelOrderAsync(int orderId, CancellationToken cancellationToken)
    {
        var userIdClaim = httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var currentUserId))
            return OrderCancelResult.Forbidden;

        var user = await userRepository.GetByIdAsync(currentUserId, cancellationToken);
        if (user is null) return OrderCancelResult.Forbidden;

        var order = await orderRepository.GetQueryable()
            .Include(o => o.User)
            .SingleOrDefaultAsync(o => o.Id == orderId, cancellationToken);
        if (order is null) return OrderCancelResult.NotFound;

        var isAdmin = user.Role == UserRole.Admin;
        var isOwner = order.UserId == currentUserId;
        if (!isAdmin && !isOwner) return OrderCancelResult.Forbidden;

        if (order.Status == OrderStatus.Cancelled) return OrderCancelResult.AlreadyCancelled;
        if (order.Status == OrderStatus.Completed) return OrderCancelResult.AlreadyCompleted;

        order.Status = OrderStatus.Cancelled;
        await orderRepository.UpdateAsync(order, cancellationToken);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return OrderCancelResult.Success;
        }
        catch
        {
            return OrderCancelResult.Error;
        }
    }
}

using MassTransit;
using Microsoft.EntityFrameworkCore;
using MiniMarketplace.Api.Constants;
using MiniMarketplace.Api.DTOs.Orders;
using MiniMarketplace.Api.Exceptions;
using MiniMarketplace.Api.Mappers;
using MiniMarketplace.Domain.Entities;
using MiniMarketplace.Domain.Enums;
using MiniMarketplace.Domain.Interfaces;
using PaymentService.DTOs.Events;

namespace MiniMarketplace.Api.Services;

public class OrderService(
    IOrderRepository orderRepository,
    IUserRepository userRepository,
    IProductRepository productRepository,
    IUnitOfWork unitOfWork,
    IPublishEndpoint publishEndpoint) : IOrderService
{
    public enum OrderCancelResult
    {
        Success,
        NotFound,
        AlreadyCancelled,
        AlreadyDelivered,
        Forbidden,
        Error,
    }

    public async Task<IEnumerable<OrderResponse>> GetOrdersByUserIdAsync(int userId, CancellationToken cancellationToken)
    {
        return await orderRepository
            .GetQueryable()
            .Where(o => o.UserId == userId)
            .Select(OrderMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);
    }

    public async Task<OrderResponse?> GetOrderByIdAsync(int orderId, CancellationToken cancellationToken)
    {
        return await orderRepository
            .GetQueryable()
            .Where(o => o.Id == orderId)
            .Select(OrderMapper.ToDtoExpression)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<OrderCancelResult> CancelOrderAsync(int orderId, int currentUserId, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(currentUserId, cancellationToken);
        if (user is null)
            return OrderCancelResult.Forbidden;

        var order = await orderRepository.GetQueryable()
            .Include(o => o.User)
            .Include(o => o.Items)
                .ThenInclude(i => i.Product)
            .SingleOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        if (order is null)
            return OrderCancelResult.NotFound;

        var isAdmin = user.Role == UserRole.Admin;
        var isOwner = order.UserId == currentUserId;
        if (!isAdmin && !isOwner)
            return OrderCancelResult.Forbidden;

        if (order.Status == OrderStatus.Cancelled)
            return OrderCancelResult.AlreadyCancelled;

        if (order.Status == OrderStatus.Delivered)
            return OrderCancelResult.AlreadyDelivered;

        try
        {
            await unitOfWork.BeginTransactionAsync(cancellationToken);

            foreach (var item in order.Items)
            {
                if (item.Product != null)
                {
                    item.Product.Stock += item.Quantity;
                    await productRepository.UpdateAsync(item.Product, cancellationToken);
                }
            }

            order.Status = OrderStatus.Cancelled;
            await orderRepository.UpdateAsync(order, cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);
            await unitOfWork.CommitTransactionAsync(cancellationToken);

            return OrderCancelResult.Success;
        }
        catch
        {
            await unitOfWork.RollbackTransactionAsync(cancellationToken);
            return OrderCancelResult.Error;
        }
    }

    public async Task<OrderResponse?> CreateOrderAsync(OrderRequest request, int currentUserId, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(currentUserId, cancellationToken)
                   ?? throw new NotFoundException(
                       string.Format(OrderMessages.UserNotFound, currentUserId)
                   );

        if (request.Items == null || !request.Items.Any())
            throw new BadRequestException(OrderMessages.OrderMustHaveItems);

        try
        {
            await unitOfWork.BeginTransactionAsync(cancellationToken);

            decimal totalAmount = 0;

            var order = new Order
            {
                UserId = user.Id,
                Status = OrderStatus.Pending
            };

            var aggregatedItems = request.Items
                .GroupBy(i => i.ProductId)
                .Select(g => new OrderItemRequest
                {
                    ProductId = g.Key,
                    Quantity = g.Sum(i => i.Quantity)
                })
                .ToList();

            foreach (var itemRequest in aggregatedItems)
            {
                var product = await productRepository.GetByIdAsync(itemRequest.ProductId, cancellationToken) ??
                    throw new NotFoundException(
                        string.Format(OrderMessages.ProductNotFound, itemRequest.ProductId)
                    );

                if (product.Stock < itemRequest.Quantity)
                {
                    throw new BadRequestException(
                        string.Format(OrderMessages.NotEnoughStock, product.Id, product.Name, itemRequest.Quantity)
                    );
                }

                product.Stock -= itemRequest.Quantity;
                product.Seller = null;
                await productRepository.UpdateAsync(product, cancellationToken);

                var orderItem = new OrderItem
                {
                    ProductId = product.Id,
                    Quantity = itemRequest.Quantity,
                    UnitPrice = product.Price
                };

                order.Items.Add(orderItem);
                totalAmount += itemRequest.Quantity * product.Price;
            }
            order.TotalAmount = totalAmount;

            await orderRepository.AddAsync(order, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await unitOfWork.CommitTransactionAsync(cancellationToken);

            var orderCreatedEvent = new OrderCreatedEvent(order.Id, order.UserId, order.TotalAmount);
            await publishEndpoint.Publish(orderCreatedEvent, cancellationToken);

            var savedOrder = await orderRepository.GetQueryable()
                .Include(o => o.User)
                .Include(o => o.Items)
                    .ThenInclude(i => i.Product)
                        .ThenInclude(p => p!.Seller)
                .SingleOrDefaultAsync(o => o.Id == order.Id, cancellationToken);

            return savedOrder is null ? null : OrderMapper.ToDtoExpression.Compile()(savedOrder);
        }
        catch
        {
            await unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }

    public async Task UpdateOrderStatusAsync(int orderId, OrderStatus newStatus, CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetByIdAsync(orderId, cancellationToken) ?? throw new NotFoundException(string.Format(OrderMessages.OrderNotFound, orderId));
        if (order.Status == newStatus) return;
        order.Status = newStatus;
        await orderRepository.UpdateAsync(order, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniMarketplace.Api.Constants;
using MiniMarketplace.Api.DTOs.Orders;
using MiniMarketplace.Api.Exceptions;
using MiniMarketplace.Api.Services;
using MiniMarketplace.Domain.Enums;
using MiniMarketplace.Domain.Interfaces;
using System.Security.Claims;
using static MiniMarketplace.Api.Services.OrderService;

namespace MiniMarketplace.Api.Controllers;

/// <summary>
/// Controller responsible for managing orders in the MiniMarketplace application.
/// Provides endpoints to retrieve, create, cancel orders, and update order status.
/// </summary>
[Route("api/[controller]")]
[ApiController]
[Authorize]
public class OrdersController(IOrderService orderService, IUserRepository userRepository) : ControllerBase
{
    /// <summary>
    /// Retrieves all orders for a specific user.
    /// Admin users can access orders for any user, while regular users can only access their own orders.
    /// </summary>
    /// <param name="userId">The unique identifier of the user whose orders are being requested.</param>
    /// <param name="cancellationToken">Cancellation token to cancel the request.</param>
    /// <returns>Returns 200 OK with a list of orders.</returns>
    [HttpGet("user/{userId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOrdersByUserId(int userId, CancellationToken cancellationToken)
    {
        if (!await userRepository.ExistsAsync(userId))
            throw new NotFoundException(string.Format(OrderMessages.UserNotFound, userId));

        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var currentUserId))
            throw new UnauthorizedException(OrderMessages.UnauthorizedUser);

        var isAdmin = User.IsInRole("Admin");
        if (!isAdmin && currentUserId != userId)
            throw new ForbiddenException(OrderMessages.ForbiddenAccess);

        var orders = await orderService.GetOrdersByUserIdAsync(userId, cancellationToken);
        return Ok(orders);
    }

    /// <summary>
    /// Retrieves a specific order by its unique identifier.
    /// Admin users can access any order, while regular users can only access their own orders.
    /// </summary>
    /// <param name="id">The unique identifier of the order.</param>
    /// <param name="cancellationToken">Cancellation token to cancel the request.</param>
    /// <returns>Returns 200 OK with the order details.</returns>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOrderById(int id, CancellationToken cancellationToken)
    {
        var order = await orderService.GetOrderByIdAsync(id, cancellationToken)
                    ?? throw new NotFoundException(string.Format(OrderMessages.OrderNotFound, id));

        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var currentUserId))
            throw new UnauthorizedException(OrderMessages.UnauthorizedUser);

        var isAdmin = User.IsInRole("Admin");
        if (!isAdmin && order.UserId != currentUserId)
            throw new ForbiddenException(OrderMessages.ForbiddenAccess);

        return Ok(order);
    }

    /// <summary>
    /// Cancels an order by its ID. Only the order owner or an administrator can cancel an order.
    /// </summary>
    /// <param name="id">The ID of the order to cancel.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>Returns 204 NoContent if successful.</returns>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> CancelOrder(int id, CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var currentUserId))
            throw new UnauthorizedException(OrderMessages.UnauthorizedUser);

        var result = await orderService.CancelOrderAsync(id, currentUserId, cancellationToken);

        _ = result switch
        {
            OrderCancelResult.NotFound => throw new NotFoundException(string.Format(OrderMessages.OrderNotFound, id)),
            OrderCancelResult.AlreadyCancelled => throw new ConflictException(OrderMessages.OrderAlreadyCancelled),
            OrderCancelResult.AlreadyDelivered => throw new ConflictException(OrderMessages.OrderAlreadyDelivered),
            OrderCancelResult.Forbidden => throw new ForbiddenException(OrderMessages.CannotCancelOrder),
            OrderCancelResult.Success => result,
            _ => throw new InternalServerErrorException(OrderMessages.ErrorCancellingOrder)
        };

        return NoContent();
    }

    /// <summary>
    /// Creates a new order.
    /// </summary>
    /// <param name="request">Order creation data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Returns 201 Created with the created order.</returns>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateOrder([FromBody] OrderRequest request, CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var currentUserId))
            throw new UnauthorizedException(OrderMessages.UnauthorizedUser);

        var order = await orderService.CreateOrderAsync(request, currentUserId, cancellationToken)
                     ?? throw new BadRequestException(OrderMessages.UnableToCreateOrder);

        return CreatedAtAction(
            nameof(GetOrderById),
            new { id = order.Id },
            order
        );
    }

    /// <summary>
    /// Updates the status of an existing order. Only administrators are allowed to perform this action.
    /// </summary>
    /// <param name="id">The unique identifier of the order to update.</param>
    /// <param name="newStatus">The new status to set for the order.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>Returns 204 NoContent if the status was successfully updated.</returns>
    [HttpPut("{id:int}/status")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateOrderStatus(int id, [FromBody] OrderStatus newStatus, CancellationToken cancellationToken)
    {
        await orderService.UpdateOrderStatusAsync(id, newStatus, cancellationToken);
        return NoContent();
    }
}

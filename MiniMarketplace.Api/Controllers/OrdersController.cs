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
    /// <response code="200">Returns a list of orders for the requested user.</response>
    /// <response code="401">Unauthorized - request is not authenticated.</response>
    /// <response code="403">Forbidden - the caller is not allowed to view these orders.</response>
    /// <response code="404">Not Found - the requested user does not exist.</response>
    /// <response code="500">Internal Server Error - an unexpected error occurred.</response>
    [HttpGet("user/{userId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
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
    /// <response code="200">The requested order details.</response>
    /// <response code="401">Unauthorized - request is not authenticated.</response>
    /// <response code="403">Forbidden - the caller is not allowed to view this order.</response>
    /// <response code="404">Not Found - no order with the specified id exists.</response>
    /// <response code="500">Internal Server Error - an unexpected error occurred.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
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
    /// <response code="204">Order cancelled successfully. No content returned.</response>
    /// <response code="401">Unauthorized - the caller is not authenticated.</response>
    /// <response code="403">Forbidden - the caller is not allowed to cancel this order.</response>
    /// <response code="404">Not Found - the order does not exist.</response>
    /// <response code="409">Conflict - the order is already cancelled or already delivered.</response>
    /// <response code="500">Internal Server Error - an unexpected error occurred.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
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
    /// <response code="201">Order created successfully.</response>
    /// <response code="400">Bad Request - the provided data is invalid.</response>
    /// <response code="401">Unauthorized - the caller is not authenticated.</response>
    /// <response code="500">Internal Server Error - an unexpected error occurred.</response>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreateOrder([FromBody] OrderRequest request, CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var currentUserId))
            throw new UnauthorizedException(OrderMessages.UnauthorizedUser);

        var order = await orderService.CreateOrderAsync(request, currentUserId, cancellationToken)
                     ?? throw new BadRequestException(OrderMessages.UnableToCreateOrder);

        return CreatedAtAction(
            nameof(GetOrderById),
            new { id = order.OrderId },
            order
        );
    }

    /// <summary>
    /// Updates the status of an existing order. Only administrators are allowed to perform this action.
    /// </summary>
    /// <param name="id">The unique identifier of the order to update.</param>
    /// <param name="newStatus">The new status to set for the order. Pending, Paid, Delivered, Cancelled.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <response code="204">Status successfully updated. No content returned.</response>
    /// <response code="401">Unauthorized - the caller is not authenticated.</response>
    /// <response code="403">Forbidden - the caller does not have permission to update the order status.</response>
    /// <response code="404">Not Found - the order with the specified id does not exist.</response>
    /// <response code="500">Internal Server Error - an unexpected error occurred.</response>
    [HttpPut("{id:int}/status")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateOrderStatus(int id, [FromBody] OrderStatus newStatus, CancellationToken cancellationToken)
    {
        await orderService.UpdateOrderStatusAsync(id, newStatus, cancellationToken);
        return NoContent();
    }
}

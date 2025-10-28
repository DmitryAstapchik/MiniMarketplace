using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniMarketplace.Api.Constants;
using MiniMarketplace.Api.DTOs.Common;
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
/// Provides endpoints to retrieve, create, and cancel orders.
/// </summary>
[Route("api/[controller]")]
[ApiController]
[Authorize]
public class OrdersController(IOrderService orderService, IUserRepository userRepository) : ControllerBase
{
    /// <summary>
    /// Retrieves all orders for a specific user.
    /// </summary>
    /// <param name="userId">The unique identifier of the user whose orders are being requested.</param>
    /// <param name="cancellationToken">Cancellation token to cancel the request.</param>
    /// <returns>
    /// Returns <see cref="OkObjectResult"/> with a list of orders if the request is valid and authorized.
    /// Returns <see cref="ErrorResponse"/> with 404 if the specified user does not exist.
    /// Returns <see cref="ErrorResponse"/> with 401 if the current user cannot be determined.
    /// Returns <see cref="ErrorResponse"/> with 403 if a non-admin user tries to access another user's orders.
    /// </returns>
    /// <remarks>
    /// This endpoint requires the user to be authenticated. Admin users can access orders for any user,
    /// while regular users can only access their own orders.
    /// </remarks>
    [HttpGet("user/{userId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetOrdersByUserId(int userId, CancellationToken cancellationToken)
    {
        if (!await userRepository.ExistsAsync(userId))
            return NotFound(new ErrorResponse { Message = string.Format(OrderMessages.UserNotFound, userId) });

        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var currentUserId))
            return Unauthorized(new ErrorResponse { Message = OrderMessages.UnauthorizedUser });

        var isAdmin = User.IsInRole("Admin");
        if (!isAdmin && currentUserId != userId)
            return StatusCode(StatusCodes.Status403Forbidden, new ErrorResponse { Message = OrderMessages.ForbiddenAccess });

        var orders = await orderService.GetOrdersByUserIdAsync(userId, cancellationToken);
        return Ok(orders);
    }

    /// <summary>
    /// Retrieves a specific order by its unique identifier.
    /// </summary>
    /// <param name="id">The unique identifier of the order.</param>
    /// <param name="cancellationToken">Cancellation token to cancel the request.</param>
    /// <returns>
    /// Returns <see cref="OkObjectResult"/> with the order details if found and the current user is authorized to view it.
    /// Returns <see cref="ErrorResponse"/> with 404 if the order with the specified ID does not exist.
    /// Returns <see cref="ErrorResponse"/> with 401 if the current user cannot be determined.
    /// Returns <see cref="ErrorResponse"/> with 403 if the user is not an admin and tries to access another user's order.
    /// </returns>
    /// <remarks>
    /// This endpoint requires the user to be authenticated. Admin users can access any order,
    /// while regular users can only access their own orders.
    /// </remarks>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOrderById(int id, CancellationToken cancellationToken)
    {
        var order = await orderService.GetOrderByIdAsync(id, cancellationToken);
        if (order == null)
            return NotFound(new ErrorResponse { Message = string.Format(OrderMessages.OrderNotFound, id) });

        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var currentUserId))
            return Unauthorized(new ErrorResponse { Message = OrderMessages.UnauthorizedUser });

        var isAdmin = User.IsInRole("Admin");
        if (!isAdmin && order.UserId != currentUserId)
            return StatusCode(StatusCodes.Status403Forbidden, new ErrorResponse { Message = OrderMessages.ForbiddenAccess });

        return Ok(order);
    }

    /// <summary>
    /// Cancels an order by its ID. 
    /// Only the order owner or an administrator can cancel an order.
    /// </summary>
    /// <param name="id">The ID of the order to cancel.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>
    /// Returns <see cref="NoContentResult"/> if the cancellation is successful.
    /// Returns <see cref="ErrorResponse"/> with 404 if the order does not exist.
    /// Returns <see cref="ErrorResponse"/> with 409 if the order is already cancelled or completed.
    /// Returns <see cref="ErrorResponse"/> with 403 if the user is not authorized to cancel this order.
    /// Returns <see cref="ErrorResponse"/> with 500 if an unexpected error occurs.
    /// </returns>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CancelOrder(int id, CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var currentUserId))
            return Unauthorized(new ErrorResponse { Message = OrderMessages.UnauthorizedUser });

        var result = await orderService.CancelOrderAsync(id, currentUserId, cancellationToken);

        return result switch
        {
            OrderCancelResult.NotFound => NotFound(new ErrorResponse { Message = string.Format(OrderMessages.OrderNotFound, id) }),
            OrderCancelResult.AlreadyCancelled => Conflict(new ErrorResponse { Message = OrderMessages.OrderAlreadyCancelled }),
            OrderCancelResult.AlreadyDelivered => Conflict(new ErrorResponse { Message = OrderMessages.OrderAlreadyDelivered }),
            OrderCancelResult.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new ErrorResponse { Message = OrderMessages.CannotCancelOrder }),
            OrderCancelResult.Success => NoContent(),
            _ => StatusCode(500, new ErrorResponse { Message = OrderMessages.ErrorCancellingOrder })
        };
    }

    /// <summary>
    /// Creates a new order.
    /// </summary>
    /// <param name="request">Order creation data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// Returns the created order with status 201.
    /// Returns <see cref="ErrorResponse"/> with 400 if the request is invalid or stock is insufficient.
    /// Returns <see cref="ErrorResponse"/> with 401 if the current user cannot be determined.
    /// </returns>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CreateOrder([FromBody] OrderRequest request, CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var currentUserId))
            return Unauthorized(new ErrorResponse { Message = OrderMessages.UnauthorizedUser });

        try
        {
            var order = await orderService.CreateOrderAsync(request, currentUserId, cancellationToken);

            if (order == null)
                return BadRequest(new ErrorResponse { Message = OrderMessages.UnableToCreateOrder });

            return CreatedAtAction(
                nameof(GetOrderById),
                new { id = order.Id },
                order
            );
        }
        catch (NotFoundException ex)
        {
            return NotFound(new ErrorResponse
            {
                Message = ex.Message
            });
        }
        catch (BadRequestException ex)
        {
            return BadRequest(new ErrorResponse { Message = ex.Message });
        }
    }

    /// <summary>
    /// Updates the status of an existing order. Only administrators are allowed to perform this action.
    /// </summary>
    /// <param name="id">The unique identifier of the order to update.</param>
    /// <param name="newStatus">The new status to set for the order. Valid values: <see cref="OrderStatus.Pending"/>, <see cref="OrderStatus.Paid"/>, <see cref="OrderStatus.Delivered"/>, <see cref="OrderStatus.Cancelled"/>.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>
    /// Returns <see cref="NoContentResult"/> if the status was successfully updated.
    /// Returns <see cref="NotFoundObjectResult"/> if the order with the specified ID does not exist.
    /// </returns>
    /// <remarks>
    /// This endpoint is restricted to users in the "Admin" role.  
    /// The <paramref name="newStatus"/> value must be a valid <see cref="OrderStatus"/> enum value; otherwise, the request will fail with a 400 Bad Request (handled automatically by model binding).  
    /// </remarks>
    [HttpPut("{id:int}/status")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateOrderStatus(int id, [FromBody] OrderStatus newStatus, CancellationToken cancellationToken)
    {
        try
        {
            await orderService.UpdateOrderStatusAsync(id, newStatus, cancellationToken);
            return NoContent();
        }
        catch (NotFoundException ex)
        {
            return NotFound(new ErrorResponse
            {
                Message = ex.Message
            });
        }
    }
}

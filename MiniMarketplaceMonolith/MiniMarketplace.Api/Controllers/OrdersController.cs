using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniMarketplace.Api.DTOs.Orders;
using MiniMarketplace.Api.Exceptions;
using MiniMarketplace.Api.Services;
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
public class OrdersController(IOrderService orderService, IUserRepository userRepository) : ControllerBase
{
    /// <summary>
    /// Retrieves all orders for a specific user.
    /// </summary>
    /// <param name="userId">The unique identifier of the user whose orders are being requested.</param>
    /// <param name="cancellationToken">Cancellation token to cancel the request.</param>
    /// <returns>
    /// Returns <see cref="OkObjectResult"/> with a list of orders if the request is valid and authorized.
    /// Returns <see cref="NotFoundObjectResult"/> if the specified user does not exist.
    /// Returns <see cref="UnauthorizedObjectResult"/> if the current user cannot be determined.
    /// Returns <see cref="StatusCodeResult"/> with 403 Forbidden if a non-admin user tries to access another user's orders.
    /// </returns>
    /// <remarks>
    /// This endpoint requires the user to be authenticated. Admin users can access orders for any user,
    /// while regular users can only access their own orders.
    /// </remarks>
    [HttpGet("user/{userId:int}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetOrdersByUserId(int userId, CancellationToken cancellationToken)
    {
        if (!await userRepository.ExistsAsync(userId))
            return NotFound($"User with ID {userId} not found.");

        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var currentUserId))
            return Unauthorized("Unable to determine current user.");

        var isAdmin = User.IsInRole("Admin");
        if (!isAdmin && currentUserId != userId)
            return StatusCode(StatusCodes.Status403Forbidden, new { Message = "You can only view your own orders." });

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
    /// Returns <see cref="NotFoundObjectResult"/> if the order with the specified ID does not exist.
    /// Returns <see cref="UnauthorizedObjectResult"/> if the current user cannot be determined.
    /// Returns <see cref="StatusCodeResult"/> with 403 Forbidden if the user is not an admin and tries to access another user's order.
    /// </returns>
    /// <remarks>
    /// This endpoint requires the user to be authenticated. Admin users can access any order,
    /// while regular users can only access their own orders.
    /// </remarks>
    [Authorize]
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]

    public async Task<IActionResult> GetOrderById(int id, CancellationToken cancellationToken)
    {
        var order = await orderService.GetOrderByIdAsync(id, cancellationToken);
        if (order == null)
            return NotFound($"Order with ID {id} not found.");

        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var currentUserId))
            return Unauthorized("Unable to determine current user.");

        var isAdmin = User.IsInRole("Admin");
        if (!isAdmin && order.UserId != currentUserId)
            return StatusCode(StatusCodes.Status403Forbidden, new { Message = "You can only view your own orders." });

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
    /// Returns <see cref="NotFoundResult"/> if the order does not exist.
    /// Returns <see cref="ConflictResult"/> if the order is already cancelled or completed.
    /// Returns <see cref="ForbidResult"/> if the user is not authorized to cancel this order.
    /// Returns <see cref="StatusCodeResult"/> with 500 if an unexpected error occurs.
    /// </returns>
    [HttpDelete("{id:int}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CancelOrder(int id, CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var currentUserId))
            return Unauthorized();

        var result = await orderService.CancelOrderAsync(id, currentUserId, cancellationToken);

        return result switch
        {
            OrderCancelResult.NotFound => NotFound($"Order with ID {id} not found."),
            OrderCancelResult.AlreadyCancelled => Conflict("Order is already cancelled."),
            OrderCancelResult.AlreadyCompleted => Conflict("Completed orders cannot be cancelled."),
            OrderCancelResult.Forbidden => Forbid(),
            OrderCancelResult.Success => NoContent(),
            _ => StatusCode(500, "Error cancelling order.")
        };
    }

    /// <summary>
    /// Creates a new order.
    /// </summary>
    /// <param name="request">Order creation data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Returns the created order with status 201.</returns>
    [HttpPost]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CreateOrder([FromBody] OrderRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var currentUserId))
            return Unauthorized();

        try
        {
            var order = await orderService.CreateOrderAsync(request, currentUserId, cancellationToken);

            if (order == null)
                return BadRequest("Unable to create order.");

            return CreatedAtAction(
                nameof(GetOrderById),
                new { id = order.Id },
                order
            );
        }
        catch (BadRequestException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}

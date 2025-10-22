using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniMarketplace.Api.Services;
using MiniMarketplace.Domain.Interfaces;
using System.Security.Claims;
using static MiniMarketplace.Api.Services.OrderService;

namespace MiniMarketplace.Api.Controllers;
[Route("api/[controller]")]
[ApiController]
public class OrdersController(IOrderService orderService, IUserRepository userRepository) : ControllerBase
{
    // GET: api/Orders/user/{userId}
    [Authorize]
    [HttpGet("user/{userId:int}")]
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

    // GET: api/Orders/{id}
    [Authorize]
    [HttpGet("{id:int}")]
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
        var result = await orderService.CancelOrderAsync(id, cancellationToken);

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
}

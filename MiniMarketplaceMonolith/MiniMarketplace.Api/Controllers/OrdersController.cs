using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniMarketplace.Api.Services;
using MiniMarketplace.Domain.Interfaces;
using System.Security.Claims;

namespace MiniMarketplace.Api.Controllers;
[Route("api/[controller]")]
[ApiController]
public class OrdersController(IOrderService orderService, IUserRepository userRepository) : ControllerBase
{
    // GET: api/Orders/user/{userId}
    [Authorize]
    [HttpGet("user/{userId:int}")]
    public async Task<IActionResult> GetOrdersByUserId(int userId)
    {
        if (!await userRepository.ExistsAsync(userId))
            return NotFound($"User with ID {userId} not found.");

        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var currentUserId))
            return Unauthorized("Unable to determine current user.");

        var isAdmin = User.IsInRole("Admin");
        if (!isAdmin && currentUserId != userId)
            return StatusCode(StatusCodes.Status403Forbidden, new { Message = "You can only view your own orders." });

        var orders = await orderService.GetOrdersByUserIdAsync(userId);
        return Ok(orders);
    }

    // GET: api/Orders/{id}
    [Authorize]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetOrderById(int id)
    {
        var order = await orderService.GetOrderByIdAsync(id);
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
}

using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniMarketplace.Api.DTOs.Auth;
using MiniMarketplace.Api.DTOs.Common;
using MiniMarketplace.Api.Extensions;
using MiniMarketplace.Api.Filters;
using MiniMarketplace.Application.Auth.Commands;
using MiniMarketplace.Application.Auth.DTOs;
using MiniMarketplace.Application.Auth.Queries;
using MiniMarketplace.Application.Common;
using System.Security.Claims;

namespace MiniMarketplace.Api.Controllers;

/// <summary>
/// Controller for handling user authentication and registration.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[ValidateModel]
public class AuthController(IMediator mediator) : ControllerBase
{
    private readonly IMediator _mediator = mediator;

    /// <summary>
    /// Registers a new user.
    /// </summary>
    /// <param name="request">The registration request containing email and password.</param>
    /// <returns>A success message if registration succeeds</returns>
    [HttpPost("register")]
    [ProducesResponseType(typeof(object), 200)]
    [ProducesResponseType(typeof(ErrorResponse), 400)]
    [ProducesResponseType(typeof(ErrorResponse), 409)]
    [ProducesResponseType(typeof(ErrorResponse), 401)]
    [ProducesResponseType(typeof(ErrorResponse), 500)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var command = new RegisterUserCommand(request.Email, request.Password);
        var result = await _mediator.Send(command);
        return result.ToActionResult();
    }

    /// <summary>
    /// User login endpoint
    /// </summary>
    /// <param name="request">Email and password</param>
    /// <returns>JWT token and user info</returns>
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), 200)]
    [ProducesResponseType(typeof(ErrorResponse), 400)]
    [ProducesResponseType(typeof(ErrorResponse), 401)]
    [ProducesResponseType(typeof(ErrorResponse), 500)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var command = new LoginUserCommand(request.Email, request.Password);
        var result = await _mediator.Send(command);
        return result.ToActionResult();
    }

    /// <summary>
    /// Get current logged-in user info
    /// </summary>
    /// <returns>User email and role</returns>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(MeResponse), 200)]
    [ProducesResponseType(typeof(ErrorResponse), 401)]
    [ProducesResponseType(typeof(ErrorResponse), 500)]
    public async Task<IActionResult> Me()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userIdClaim is null || !int.TryParse(userIdClaim, out var userId))
            return Unauthorized(new ErrorResponse { Message = "Invalid token" });

        var query = new GetCurrentUserQuery(userId);
        var result = await _mediator.Send(query);
        return result.ToActionResult();
    }

    /// <summary>
    /// Updates the profile of the current authenticated user.
    /// </summary>
    /// <param name="request">New email and password</param>
    /// <returns>Returns a JWT token, email, and role of the user</returns>
    [HttpPut("me")]
    [Authorize]
    [ProducesResponseType(typeof(LoginResponse), 200)]
    [ProducesResponseType(typeof(ErrorResponse), 400)]
    [ProducesResponseType(typeof(ErrorResponse), 401)]
    [ProducesResponseType(typeof(ErrorResponse), 500)]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userIdClaim is null || !int.TryParse(userIdClaim, out var userId))
            return Unauthorized(new ErrorResponse { Message = "Invalid token" });

        var command = new UpdateUserProfileCommand(userId, request.Email, request.Password);
        var result = await _mediator.Send(command);
        return result.ToActionResult();
    }
}

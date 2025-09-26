using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniMarketplace.Api.DTOs.Auth;
using MiniMarketplace.Api.DTOs.Common;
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
    /// <returns>
    /// Returns 200 OK with a success message if registration succeeds,
    /// 400 BadRequest if validation fails,
    /// 409 Conflict if the email already exists,
    /// 401 Unauthorized if the user is not authorized,
    /// 500 InternalServerError for unexpected errors.
    /// </returns>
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

        if (!result.Success)
        {
            return result.ErrorType switch
            {
                ErrorType.Validation => BadRequest(new ErrorResponse { Message = "Validation failed", Errors = result.Errors }),
                ErrorType.Conflict => Conflict(new ErrorResponse { Message = "Conflict occurred", Errors = result.Errors }),
                ErrorType.Unauthorized => Unauthorized(new ErrorResponse { Message = "Unauthorized", Errors = result.Errors }),
                _ => StatusCode(500, new ErrorResponse { Message = "Internal server error", Errors = result.Errors })
            };
        }

        return Ok(new { Message = Messages.UserRegistered });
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
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var command = new LoginUserCommand(request.Email, request.Password);
        var result = await _mediator.Send(command);

        if (!result.Success)
        {
            return result.ErrorType switch
            {
                ErrorType.Validation => BadRequest(new ErrorResponse { Message = "Validation failed", Errors = result.Errors }),
                ErrorType.Unauthorized => Unauthorized(new ErrorResponse { Message = "Unauthorized", Errors = result.Errors }),
                _ => StatusCode(500, new ErrorResponse { Message = "Internal server error", Errors = result.Errors })
            };
        }

        return Ok(result.Value);
    }

    /// <summary>
    /// Get current logged-in user info
    /// </summary>
    /// <returns>User email and role</returns>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(MeResponse), 200)]
    [ProducesResponseType(typeof(ErrorResponse), 401)]
    public async Task<IActionResult> Me()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (userIdClaim == null)
            return Unauthorized(new ErrorResponse { Message = "Invalid token" });

        if (!int.TryParse(userIdClaim, out var userId))
            return Unauthorized(new ErrorResponse { Message = "Invalid user id in token" });

        var result = await _mediator.Send(new GetCurrentUserQuery(userId));

        if (!result.Success)
            return Unauthorized(new ErrorResponse { Message = result.Errors.FirstOrDefault() ?? "Unauthorized" });

        return Ok(result.Value);
    }
}

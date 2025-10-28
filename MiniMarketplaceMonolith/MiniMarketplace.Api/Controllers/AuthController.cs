using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniMarketplace.Api.DTOs.Auth;
using MiniMarketplace.Api.DTOs.Common;
using MiniMarketplace.Api.Extensions;
using MiniMarketplace.Application.Auth.Commands;
using MiniMarketplace.Application.Auth.DTOs;
using MiniMarketplace.Application.Auth.Queries;
using MiniMarketplace.Domain.Constants;
using System.Security.Claims;

namespace MiniMarketplace.Api.Controllers;

/// <summary>
/// Controller for handling user authentication, registration, and profile management.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AuthController(IMediator mediator) : ControllerBase
{
    private readonly IMediator _mediator = mediator;

    /// <summary>
    /// Registers a new user account.
    /// </summary>
    /// <param name="request">The registration request containing email and password.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <response code="200">Registration succeeded with a success message.</response>
    /// <response code="400">Invalid input model.</response>
    /// <response code="409">Email is already taken.</response>
    /// <response code="500">Unexpected server error.</response>
    [HttpPost("register")]
    [ProducesResponseType(typeof(object), 200)]
    [ProducesResponseType(typeof(ErrorResponse), 400)]
    [ProducesResponseType(typeof(ErrorResponse), 409)]
    [ProducesResponseType(typeof(ErrorResponse), 500)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        var command = new RegisterUserCommand(request.Email, request.Password, request.Name);
        var result = await _mediator.Send(command, cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Logs in a user using JSON body (application/json).
    /// </summary>
    /// <param name="request">The login request containing email and password.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Returns a JWT token and user information if credentials are correct.</returns>
    /// <response code="200">Login successful. Returns JWT token and user information.</response>
    /// <response code="400">Invalid input model or missing required fields.</response>
    /// <response code="401">Credentials are incorrect.</response>
    /// <response code="500">Unexpected server error.</response>
    [HttpPost("login-json")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(LoginResponse), 200)]
    [ProducesResponseType(typeof(ErrorResponse), 400)]
    [ProducesResponseType(typeof(ErrorResponse), 401)]
    [ProducesResponseType(typeof(ErrorResponse), 500)]
    public async Task<IActionResult> LoginJson([FromBody] LoginJsonRequest request, CancellationToken cancellationToken)
    {
        var command = new LoginUserCommand(request.Email, request.Password);
        var result = await _mediator.Send(command, cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Logs in a user using form data (application/x-www-form-urlencoded).
    /// </summary>
    /// <param name="request">The login request containing email and password.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Returns a JWT token and user information if credentials are correct.</returns>
    /// <response code="200">Login successful. Returns JWT token and user information.</response>
    /// <response code="400">Invalid input model or missing required fields.</response>
    /// <response code="401">Credentials are incorrect.</response>
    /// <response code="500">Unexpected server error.</response>
    [HttpPost("login-form")]
    [Consumes("application/x-www-form-urlencoded")]
    [ProducesResponseType(typeof(LoginResponse), 200)]
    [ProducesResponseType(typeof(ErrorResponse), 400)]
    [ProducesResponseType(typeof(ErrorResponse), 401)]
    [ProducesResponseType(typeof(ErrorResponse), 500)]
    public async Task<IActionResult> LoginForm([FromForm] LoginFormRequest request, CancellationToken cancellationToken)
    {
        var email = request.Username;
        var command = new LoginUserCommand(email, request.Password);
        var result = await _mediator.Send(command, cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Retrieves information about the currently authenticated user.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <response code="200">Returns user email and role.</response>
    /// <response code="401">JWT token is missing or invalid.</response>
    /// <response code="500">Unexpected server error.</response>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(MeResponse), 200)]
    [ProducesResponseType(typeof(ErrorResponse), 401)]
    [ProducesResponseType(typeof(ErrorResponse), 500)]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userIdClaim is null || !int.TryParse(userIdClaim, out var userId))
            return Unauthorized(new ErrorResponse { Message = AuthMessages.TokenInvalid });

        var query = new GetCurrentUserQuery(userId);
        var result = await _mediator.Send(query, cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Updates the profile of the currently authenticated user.
    /// </summary>
    /// <param name="request">The request containing new email and/or password.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <response code="200">Profile updated successfully, returns new JWT token, email, and role.</response>
    /// <response code="400">Invalid input data.</response>
    /// <response code="401">JWT token is missing or invalid.</response>
    /// <response code="500">Unexpected server error.</response>
    [HttpPut("me")]
    [Authorize]
    [ProducesResponseType(typeof(LoginResponse), 200)]
    [ProducesResponseType(typeof(ErrorResponse), 400)]
    [ProducesResponseType(typeof(ErrorResponse), 401)]
    [ProducesResponseType(typeof(ErrorResponse), 500)]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userIdClaim is null || !int.TryParse(userIdClaim, out var userId))
            return Unauthorized(new ErrorResponse { Message = AuthMessages.TokenInvalid });

        var command = new UpdateUserProfileCommand(userId, request.Email, request.Password, request.Name);
        var result = await _mediator.Send(command, cancellationToken);
        return result.ToActionResult();
    }
}

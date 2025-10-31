using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniMarketplace.Api.DTOs.Auth;
using MiniMarketplace.Api.Exceptions;
using MiniMarketplace.Api.Extensions;
using MiniMarketplace.Application.Auth.Commands;
using MiniMarketplace.Application.Auth.DTOs;
using MiniMarketplace.Application.Auth.Queries;
using MiniMarketplace.Domain.Constants;
using System.Security.Claims;

namespace MiniMarketplace.Api.Controllers;

/// <summary>
/// Controller for handling user authentication, registration, and profile management.
/// Errors are handled globally via middleware, which returns JSON with `error` and `status`.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AuthController(IMediator mediator) : ControllerBase
{
    /// <summary>
    /// Registers a new user account.
    /// </summary>
    /// <param name="request">The registration request containing email and password.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <response code="200">Registration succeeded with a success message.</response>
    /// <response code="409">Email is already taken. Handled by middleware.</response>
    /// <response code="500">Unexpected server error. Handled by middleware.</response>
    [HttpPost("register")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        var command = new RegisterUserCommand(request.Email, request.Password, request.Name);
        var result = await mediator.Send(command, cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Logs in a user using JSON body.
    /// </summary>
    /// <param name="request">The login request containing email and password.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <response code="200">Login successful. Returns JWT token and user information.</response>
    /// <response code="401">Invalid credentials. Handled by middleware.</response>
    /// <response code="500">Unexpected server error. Handled by middleware.</response>
    [HttpPost("login-json")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> LoginJson([FromBody] LoginJsonRequest request, CancellationToken cancellationToken)
    {
        var command = new LoginUserCommand(request.Email, request.Password);
        var result = await mediator.Send(command, cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Logs in a user using form data.
    /// </summary>
    /// <param name="request">The login request containing email and password.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <response code="200">Login successful. Returns JWT token and user information.</response>
    /// <response code="401">Invalid credentials. Handled by middleware.</response>
    /// <response code="500">Unexpected server error. Handled by middleware.</response>
    [HttpPost("login-form")]
    [Consumes("application/x-www-form-urlencoded")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> LoginForm([FromForm] LoginFormRequest request, CancellationToken cancellationToken)
    {
        var email = request.Username;
        var command = new LoginUserCommand(email, request.Password);
        var result = await mediator.Send(command, cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Retrieves information about the currently authenticated user.
    /// Errors such as invalid token are handled by middleware.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <response code="200">Returns user email and role.</response>
    /// <response code="401">JWT token is missing or invalid. Handled by middleware.</response>
    /// <response code="500">Unexpected server error. Handled by middleware.</response>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(MeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var userId))
            throw new UnauthorizedException(AuthMessages.TokenInvalid);

        var query = new GetCurrentUserQuery(userId);
        var result = await mediator.Send(query, cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Updates the profile of the currently authenticated user.
    /// Errors such as invalid token or invalid input are handled by middleware.
    /// </summary>
    /// <param name="request">The request containing new email, password, or name.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <response code="200">Profile updated successfully, returns new JWT token, email, and role.</response>
    /// <response code="400">Invalid input data. Handled by middleware.</response>
    /// <response code="401">JWT token is missing or invalid. Handled by middleware.</response>
    /// <response code="500">Unexpected server error. Handled by middleware.</response>
    [HttpPut("me")]
    [Authorize]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var userId))
            throw new UnauthorizedException(AuthMessages.TokenInvalid);

        var command = new UpdateUserProfileCommand(userId, request.Email, request.Password, request.Name);
        var result = await mediator.Send(command, cancellationToken);
        return result.ToActionResult();
    }
}

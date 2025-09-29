using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using MiniMarketplace.Application.Auth.Commands;
using MiniMarketplace.Application.Auth.DTOs;
using MiniMarketplace.Application.Common;
using MiniMarketplace.Domain.Entities;
using MiniMarketplace.Domain.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace MiniMarketplace.Application.Auth.Handlers;

public class LoginUserHandler(IUserRepository userRepository, IJwtTokenService jwtTokenService) : IRequestHandler<LoginUserCommand, CommandResult<LoginResponse>>
{
    private readonly IUserRepository _userRepository = userRepository;
    private readonly IJwtTokenService _jwtTokenService = jwtTokenService;

    public async Task<CommandResult<LoginResponse>> Handle(LoginUserCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email);
        if (user is null)
            return CommandResult<LoginResponse>.Fail(["Invalid email or password"], ErrorType.Unauthorized);

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return CommandResult<LoginResponse>.Fail(["Invalid email or password"], ErrorType.Unauthorized);

        var token = _jwtTokenService.GenerateToken(user);

        var result = new LoginResponse(token, user.Email, user.Role);

        return CommandResult<LoginResponse>.Ok(result);
    }
}

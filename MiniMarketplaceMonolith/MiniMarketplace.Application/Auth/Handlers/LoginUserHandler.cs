using MediatR;
using MiniMarketplace.Application.Auth.Commands;
using MiniMarketplace.Application.Auth.DTOs;
using MiniMarketplace.Application.Common;
using MiniMarketplace.Domain.Constants;
using MiniMarketplace.Domain.Interfaces;

namespace MiniMarketplace.Application.Auth.Handlers;

public class LoginUserHandler(IUserRepository userRepository, IJwtTokenService jwtTokenService) : IRequestHandler<LoginUserCommand, CommandResult<LoginResponse>>
{
    private readonly IUserRepository _userRepository = userRepository;
    private readonly IJwtTokenService _jwtTokenService = jwtTokenService;

    public async Task<CommandResult<LoginResponse>> Handle(LoginUserCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email);
        if (user is null)
            return CommandResult<LoginResponse>.Fail([AuthMessages.LoginFailed], ErrorType.Unauthorized);

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return CommandResult<LoginResponse>.Fail([AuthMessages.LoginFailed], ErrorType.Unauthorized);

        var token = _jwtTokenService.GenerateToken(user);

        var result = new LoginResponse(token, user.Email, user.Role);

        return CommandResult<LoginResponse>.Ok(result);
    }
}

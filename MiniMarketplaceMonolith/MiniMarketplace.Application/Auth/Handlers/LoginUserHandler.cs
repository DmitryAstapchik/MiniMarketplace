using MediatR;

using MiniMarketplace.Application.Auth.Commands;
using MiniMarketplace.Application.Auth.DTOs;
using MiniMarketplace.Application.Common;
using MiniMarketplace.Domain.Constants;
using MiniMarketplace.Domain.Interfaces;

namespace MiniMarketplace.Application.Auth.Handlers;

public class LoginUserHandler(IUnitOfWork unitOfWork, IJwtTokenService jwtTokenService) : IRequestHandler<LoginUserCommand, CommandResult<LoginResponse>>
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IJwtTokenService _jwtTokenService = jwtTokenService;

    public async Task<CommandResult<LoginResponse>> Handle(LoginUserCommand request, CancellationToken cancellationToken)
    {
        var user = await _unitOfWork.Users.GetByEmailAsync(request.Email, cancellationToken);
        if (user is null)
            return CommandResult<LoginResponse>.Fail([AuthMessages.LoginFailed], ErrorType.Unauthorized);

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return CommandResult<LoginResponse>.Fail([AuthMessages.LoginFailed], ErrorType.Unauthorized);

        var token = _jwtTokenService.GenerateToken(user);

        var result = new LoginResponse(token, user.Email, user.Role, user.Name);

        return CommandResult<LoginResponse>.Ok(result);
    }
}

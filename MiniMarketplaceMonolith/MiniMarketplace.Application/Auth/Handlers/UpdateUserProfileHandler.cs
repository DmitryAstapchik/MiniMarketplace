using MediatR;
using MiniMarketplace.Api.DTOs.Auth;
using MiniMarketplace.Application.Auth.Commands;
using MiniMarketplace.Application.Auth.DTOs;
using MiniMarketplace.Application.Common;
using MiniMarketplace.Domain.Interfaces;

namespace MiniMarketplace.Application.Auth.Handlers;

public class UpdateUserProfileHandler : IRequestHandler<UpdateUserProfileCommand, CommandResult<LoginResponse>>
{
    private readonly IUserRepository _userRepository;
    private readonly IJwtTokenService _jwtTokenService;

    public UpdateUserProfileHandler(IUserRepository userRepository, IJwtTokenService jwtTokenService)
    {
        _userRepository = userRepository;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<CommandResult<LoginResponse>> Handle(UpdateUserProfileCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user == null)
            return CommandResult<LoginResponse>.Fail(["User not found"], ErrorType.Unauthorized);

        if (!string.IsNullOrEmpty(request.Email))
        {
            user.Email = request.Email;
        }
        if (!string.IsNullOrEmpty(request.Password))
        {
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);
        }

        await _userRepository.UpdateAsync(user, cancellationToken);

        var token = _jwtTokenService.GenerateToken(user);

        var response = new LoginResponse(token, user.Email, user.Role);
        return CommandResult<LoginResponse>.Ok(response);
    }
}

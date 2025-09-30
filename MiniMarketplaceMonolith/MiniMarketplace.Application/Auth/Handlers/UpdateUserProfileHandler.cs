using MediatR;
using MiniMarketplace.Application.Auth.Commands;
using MiniMarketplace.Application.Auth.DTOs;
using MiniMarketplace.Application.Common;
using MiniMarketplace.Domain.Constants;
using MiniMarketplace.Domain.Interfaces;

namespace MiniMarketplace.Application.Auth.Handlers;

public class UpdateUserProfileHandler(IUserRepository userRepository, IJwtTokenService jwtTokenService) : IRequestHandler<UpdateUserProfileCommand, CommandResult<LoginResponse>>
{
    private readonly IUserRepository _userRepository = userRepository;
    private readonly IJwtTokenService _jwtTokenService = jwtTokenService;

    public async Task<CommandResult<LoginResponse>> Handle(UpdateUserProfileCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user == null)
            return CommandResult<LoginResponse>.Fail([AuthMessages.UserNotFound], ErrorType.Unauthorized);

        if (!string.IsNullOrEmpty(request.Email))
        {
            if (await _userRepository.EmailExistsAsync(request.Email, user.Id, cancellationToken))
            {
                return CommandResult<LoginResponse>.Fail([AuthMessages.EmailAlreadyTaken], ErrorType.Validation);
            }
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

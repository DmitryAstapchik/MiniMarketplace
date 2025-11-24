using MediatR;

using MiniMarketplace.Application.Auth.Commands;
using MiniMarketplace.Application.Auth.DTOs;
using MiniMarketplace.Application.Common;
using MiniMarketplace.Domain.Constants;
using MiniMarketplace.Domain.Interfaces;

namespace MiniMarketplace.Application.Auth.Handlers;

public class UpdateUserProfileHandler(
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IJwtTokenService jwtTokenService) : IRequestHandler<UpdateUserProfileCommand, CommandResult<LoginResponse>>
{
    public async Task<CommandResult<LoginResponse>> Handle(UpdateUserProfileCommand request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user == null)
            return CommandResult<LoginResponse>.Fail([AuthMessages.UserNotFound], ErrorType.NotFound);

        if (!string.IsNullOrEmpty(request.Email))
        {
            if (await userRepository.EmailExistsAsync(request.Email, cancellationToken, user.Id))
            {
                return CommandResult<LoginResponse>.Fail([AuthMessages.EmailAlreadyTaken], ErrorType.Validation);
            }
            user.Email = request.Email;
        }

        if (!string.IsNullOrEmpty(request.Password))
        {
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);
        }

        if (!string.IsNullOrEmpty(request.Name))
        {
            user.Name = request.Name;
        }

        await userRepository.UpdateAsync(user, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var token = jwtTokenService.GenerateToken(user);
        var response = new LoginResponse(token, user.Email, user.Role, user.Name);
        return CommandResult<LoginResponse>.Ok(response);
    }
}

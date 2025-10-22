using MediatR;

using MiniMarketplace.Application.Auth.Commands;
using MiniMarketplace.Application.Auth.DTOs;
using MiniMarketplace.Application.Common;
using MiniMarketplace.Domain.Constants;
using MiniMarketplace.Domain.Interfaces;

namespace MiniMarketplace.Application.Auth.Handlers;

public class UpdateUserProfileHandler(IUnitOfWork unitOfWork, IJwtTokenService jwtTokenService) : IRequestHandler<UpdateUserProfileCommand, CommandResult<LoginResponse>>
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IJwtTokenService _jwtTokenService = jwtTokenService;

    public async Task<CommandResult<LoginResponse>> Handle(UpdateUserProfileCommand request, CancellationToken cancellationToken)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(request.UserId, cancellationToken);
        if (user == null)
            return CommandResult<LoginResponse>.Fail([AuthMessages.UserNotFound], ErrorType.NotFound);

        if (!string.IsNullOrEmpty(request.Email))
        {
            if (await _unitOfWork.Users.EmailExistsAsync(request.Email, user.Id, cancellationToken))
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

        await _unitOfWork.Users.UpdateAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var token = _jwtTokenService.GenerateToken(user);
        var response = new LoginResponse(token, user.Email, user.Role, user.Name);
        return CommandResult<LoginResponse>.Ok(response);
    }
}

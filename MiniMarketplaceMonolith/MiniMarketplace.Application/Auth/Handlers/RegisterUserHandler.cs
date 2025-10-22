using MediatR;

using MiniMarketplace.Application.Auth.Commands;
using MiniMarketplace.Application.Common;
using MiniMarketplace.Domain.Constants;
using MiniMarketplace.Domain.Entities;
using MiniMarketplace.Domain.Enums;
using MiniMarketplace.Domain.Interfaces;

namespace MiniMarketplace.Application.Auth.Handlers;

public class RegisterUserHandler(IUnitOfWork unitOfWork) : IRequestHandler<RegisterUserCommand, CommandResult<object>>
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    public async Task<CommandResult<object>> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        var existingUser = await _unitOfWork.Users.GetByEmailAsync(request.Email, cancellationToken);
        if (existingUser != null)
        {
            return CommandResult<object>.Fail(
                [AuthMessages.EmailAlreadyTaken],
                ErrorType.Conflict
            );
        }

        var user = new User
        {
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Name = request.Name,
            Role = UserRole.Customer
        };

        await _unitOfWork.Users.AddAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CommandResult<object>.Ok(AuthMessages.RegistrationSuccess);
    }
}

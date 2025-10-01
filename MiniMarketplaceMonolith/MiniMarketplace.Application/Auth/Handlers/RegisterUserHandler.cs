using MediatR;
using MiniMarketplace.Application.Auth.Commands;
using MiniMarketplace.Application.Common;
using MiniMarketplace.Domain.Constants;
using MiniMarketplace.Domain.Entities;
using MiniMarketplace.Domain.Enums;
using MiniMarketplace.Domain.Interfaces;

namespace MiniMarketplace.Application.Auth.Handlers;

public class RegisterUserHandler(IUserRepository userRepository) : IRequestHandler<RegisterUserCommand, CommandResult<object>>
{
    private readonly IUserRepository _userRepository = userRepository;

    public async Task<CommandResult<object>> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        var existingUser = await _userRepository.GetByEmailAsync(request.Email, cancellationToken);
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
            Role = UserRole.Customer.ToString()
        };

        await _userRepository.AddAsync(user, cancellationToken);

        return CommandResult<object>.Ok(AuthMessages.RegistrationSuccess);
    }
}

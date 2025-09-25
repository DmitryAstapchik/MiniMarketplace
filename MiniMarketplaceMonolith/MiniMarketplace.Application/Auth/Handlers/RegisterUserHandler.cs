using MediatR;
using MiniMarketplace.Application.Auth.Commands;
using MiniMarketplace.Application.Common;
using MiniMarketplace.Domain.Entities;
using MiniMarketplace.Domain.Interfaces;

namespace MiniMarketplace.Application.Auth.Handlers;

public class RegisterUserHandler(IUserRepository userRepository) : IRequestHandler<RegisterUserCommand, CommandResult>
{
    private readonly IUserRepository _userRepository = userRepository;

    public async Task<CommandResult> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        var existingUser = await _userRepository.GetByEmailAsync(request.Email);
        if (existingUser != null)
        {
            return CommandResult.Fail(
                ["Email already exists"],
                ErrorType.Conflict
            );
        }

        var user = new User
        {
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = "customer"
        };

        await _userRepository.AddAsync(user, cancellationToken);

        return CommandResult.Ok();
    }
}

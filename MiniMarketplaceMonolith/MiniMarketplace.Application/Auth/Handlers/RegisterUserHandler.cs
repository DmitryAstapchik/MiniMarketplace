using MediatR;
using MiniMarketplace.Application.Auth.Commands;
using MiniMarketplace.Application.Common;
using MiniMarketplace.Domain.Entities;
using MiniMarketplace.Domain.Interfaces;
using System.Security.Cryptography;
using System.Text;

namespace MiniMarketplace.Application.Auth.Handlers;

public class RegisterUserHandler : IRequestHandler<RegisterUserCommand, CommandResult>
{
    private readonly IUserRepository _userRepository;

    public RegisterUserHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<CommandResult> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        var existingUser = await _userRepository.GetByEmailAsync(request.Email);
        if (existingUser != null)
        {
            return CommandResult.Fail("A user with this email already exists.");
        }

        var user = new User
        {
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = "customer"
        };

        await _userRepository.AddAsync(user);

        return CommandResult.Ok();
    }
}

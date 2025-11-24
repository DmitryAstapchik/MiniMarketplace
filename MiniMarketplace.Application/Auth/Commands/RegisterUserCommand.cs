using MediatR;

using MiniMarketplace.Application.Common;

namespace MiniMarketplace.Application.Auth.Commands;

public record RegisterUserCommand(string Email, string Password, string Name) : IRequest<CommandResult<object>>;

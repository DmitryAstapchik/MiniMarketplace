using MediatR;
using MiniMarketplace.Application.Common;

namespace MiniMarketplace.Application.Auth.Commands;

public record RegisterUserCommand(string Email, string Password) : IRequest<CommandResult<object>>;

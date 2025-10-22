using MediatR;

using MiniMarketplace.Application.Auth.DTOs;
using MiniMarketplace.Application.Common;

namespace MiniMarketplace.Application.Auth.Commands;

public record LoginUserCommand(string Email, string Password) : IRequest<CommandResult<LoginResponse>>;

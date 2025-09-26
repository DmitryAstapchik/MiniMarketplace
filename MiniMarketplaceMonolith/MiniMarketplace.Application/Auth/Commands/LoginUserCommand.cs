using MediatR;
using MiniMarketplace.Application.Common;
using MiniMarketplace.Application.Auth.DTOs;

namespace MiniMarketplace.Application.Auth.Commands;

public record LoginUserCommand(string Email, string Password) : IRequest<CommandResult<LoginResponse>>;

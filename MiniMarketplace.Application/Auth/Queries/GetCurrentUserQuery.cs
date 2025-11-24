using MediatR;

using MiniMarketplace.Application.Auth.DTOs;
using MiniMarketplace.Application.Common;

namespace MiniMarketplace.Application.Auth.Queries;

public record GetCurrentUserQuery(int UserId) : IRequest<CommandResult<MeResponse>>;

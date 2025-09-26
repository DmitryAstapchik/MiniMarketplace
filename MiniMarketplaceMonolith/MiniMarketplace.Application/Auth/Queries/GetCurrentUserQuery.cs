using MediatR;
using MiniMarketplace.Api.DTOs.Auth;
using MiniMarketplace.Application.Common;
using System.Net;

namespace MiniMarketplace.Application.Auth.Queries;

public record GetCurrentUserQuery(string UserId) : IRequest<CommandResult<MeResponse>>;

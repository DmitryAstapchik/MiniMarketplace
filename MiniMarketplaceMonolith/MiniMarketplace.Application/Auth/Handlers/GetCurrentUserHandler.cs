using MediatR;

using MiniMarketplace.Application.Auth.DTOs;
using MiniMarketplace.Application.Auth.Queries;
using MiniMarketplace.Application.Common;
using MiniMarketplace.Domain.Constants;
using MiniMarketplace.Domain.Interfaces;

namespace MiniMarketplace.Application.Auth.Handlers;

public class GetCurrentUserHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetCurrentUserQuery, CommandResult<MeResponse>>
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    public async Task<CommandResult<MeResponse>> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(request.UserId, cancellationToken);

        if (user == null)
            return CommandResult<MeResponse>.Fail(
                [AuthMessages.UserNotFound],
                ErrorType.Unauthorized
            );

        return CommandResult<MeResponse>.Ok(new MeResponse(user.Email, user.Role, user.Name));
    }
}

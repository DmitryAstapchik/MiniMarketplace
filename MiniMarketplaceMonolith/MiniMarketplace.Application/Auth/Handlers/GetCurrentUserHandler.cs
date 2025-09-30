using MediatR;
using MiniMarketplace.Application.Auth.DTOs;
using MiniMarketplace.Application.Auth.Queries;
using MiniMarketplace.Application.Common;
using MiniMarketplace.Domain.Constants;
using MiniMarketplace.Domain.Interfaces;

namespace MiniMarketplace.Application.Auth.Handlers;

public class GetCurrentUserHandler(IUserRepository userRepository) : IRequestHandler<GetCurrentUserQuery, CommandResult<MeResponse>>
{
    private readonly IUserRepository _userRepository = userRepository;

    public async Task<CommandResult<MeResponse>> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(request.UserId, cancellationToken);

        if (user == null)
            return CommandResult<MeResponse>.Fail(
                [AuthMessages.UserNotFound],
                ErrorType.Unauthorized
            );

        return CommandResult<MeResponse>.Ok(new MeResponse(user.Email, user.Role));
    }
}

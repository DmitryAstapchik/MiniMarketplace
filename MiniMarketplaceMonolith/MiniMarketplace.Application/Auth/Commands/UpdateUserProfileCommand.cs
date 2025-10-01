namespace MiniMarketplace.Application.Auth.Commands
{
    using MediatR;
    using MiniMarketplace.Application.Common;

    public record UpdateUserProfileCommand(int UserId, string? Email, string? Password) : IRequest<CommandResult<DTOs.LoginResponse>>;
}

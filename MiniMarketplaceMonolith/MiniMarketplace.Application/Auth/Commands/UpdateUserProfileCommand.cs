namespace MiniMarketplace.Application.Auth.Commands
{
    using MediatR;
    using MiniMarketplace.Application.Common;

    public record UpdateUserProfileCommand(int UserId, string? Email, string? Password, string? Name) : IRequest<CommandResult<DTOs.LoginResponse>>;
}

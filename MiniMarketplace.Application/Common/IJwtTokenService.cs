using MiniMarketplace.Domain.Entities;

namespace MiniMarketplace.Application.Common;

public interface IJwtTokenService
{
    string GenerateToken(User user);
}

using MiniMarketplace.Domain.Entities;

namespace MiniMarketplace.Domain.Interfaces;

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken);
    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken, int? excludeUserId = null);
    Task<bool> ExistsAsync(int userId);
}

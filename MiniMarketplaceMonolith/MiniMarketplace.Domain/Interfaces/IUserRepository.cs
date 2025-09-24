using MiniMarketplace.Domain.Entities;

namespace MiniMarketplace.Domain.Interfaces;

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByEmailAsync(string email);
}

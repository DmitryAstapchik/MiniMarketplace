using Microsoft.EntityFrameworkCore;

using MiniMarketplace.Domain.Entities;
using MiniMarketplace.Domain.Interfaces;
using MiniMarketplace.Infrastructure.Persistence;

namespace MiniMarketplace.Infrastructure.Repositories;

public class UserRepository(AppDbContext context) : BaseRepository<User>(context), IUserRepository
{
    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken)
    {
        return await _dbSet.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email, cancellationToken: cancellationToken);
    }

    public async Task<bool> EmailExistsAsync(string email, int? excludeUserId, CancellationToken cancellationToken)
    {
        return await _dbSet.AsNoTracking().AnyAsync(u => u.Email == email && u.Id != excludeUserId, cancellationToken);
    }

    public async Task<bool> ExistsAsync(int userId)
    {
        return await _dbSet.AsNoTracking().AnyAsync(u => u.Id == userId);
    }
}

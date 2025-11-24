using Microsoft.EntityFrameworkCore;

using MiniMarketplace.Domain.Interfaces;
using MiniMarketplace.Infrastructure.Persistence;

namespace MiniMarketplace.Infrastructure.Repositories
{
    public class UnitOfWork(AppDbContext context) : IUnitOfWork
    {
        public async Task<int> SaveChangesAsync(CancellationToken cancellationToken) =>
            await context.SaveChangesAsync(cancellationToken);

        public async Task ExecuteSqlRawAsync(string sql, CancellationToken cancellationToken) =>
            await context.Database.ExecuteSqlRawAsync(sql, cancellationToken);

        public async Task BeginTransactionAsync(CancellationToken cancellationToken) =>
            await context.Database.BeginTransactionAsync(cancellationToken);

        public async Task CommitTransactionAsync(CancellationToken cancellationToken) =>
            await context.Database.CurrentTransaction!.CommitAsync(cancellationToken);

        public async Task RollbackTransactionAsync(CancellationToken cancellationToken) =>
            await context.Database.CurrentTransaction!.RollbackAsync(cancellationToken);
    }
}
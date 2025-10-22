using Microsoft.EntityFrameworkCore;

using MiniMarketplace.Domain.Interfaces;
using MiniMarketplace.Infrastructure.Persistence;

namespace MiniMarketplace.Infrastructure.Repositories;

public class UnitOfWork(
    AppDbContext context,
    IProductRepository productRepository,
    IUserRepository userRepository,
    IOrderRepository orderRepository,
    IOrderItemRepository orderItemRepository
) : IUnitOfWork
{
    public IProductRepository Products { get; } = productRepository;
    public IUserRepository Users { get; } = userRepository;
    public IOrderRepository Orders { get; } = orderRepository;
    public IOrderItemRepository OrderItems { get; } = orderItemRepository;

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await context.SaveChangesAsync(cancellationToken);
    }

    public async Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken cancellationToken = default)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, cancellationToken);
        try
        {
            await action();
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public void Dispose()
    {
        context.Dispose();
        GC.SuppressFinalize(this);
    }
}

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

    public void Dispose()
    {
        context.Dispose();
        GC.SuppressFinalize(this);
    }
}

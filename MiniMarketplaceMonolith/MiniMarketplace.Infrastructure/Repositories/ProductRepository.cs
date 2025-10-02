using Microsoft.EntityFrameworkCore;
using MiniMarketplace.Domain.Entities;
using MiniMarketplace.Domain.Interfaces;
using MiniMarketplace.Infrastructure.Persistence;

namespace MiniMarketplace.Infrastructure.Repositories;

public class ProductRepository(AppDbContext context) : BaseRepository<Product>(context), IProductRepository
{
    public async Task<IEnumerable<Product>> GetProductsBySellerAsync(int sellerId, CancellationToken cancellationToken = default) =>
        await _dbSet.Where(p => p.SellerId == sellerId).ToListAsync(cancellationToken);

    public async Task<IEnumerable<Product>> GetOnSaleProductsAsync(CancellationToken cancellationToken = default) =>
        await _dbSet.Where(p => p.OnSale).ToListAsync(cancellationToken);
}

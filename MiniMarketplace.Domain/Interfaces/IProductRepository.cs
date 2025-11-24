using MiniMarketplace.Domain.Entities;

namespace MiniMarketplace.Domain.Interfaces;

public interface IProductRepository : IRepository<Product>
{
    Task<IEnumerable<Product>> GetProductsBySellerAsync(int sellerId, CancellationToken cancellationToken);
    Task<IEnumerable<Product>> GetOnSaleProductsAsync(CancellationToken cancellationToken);
}

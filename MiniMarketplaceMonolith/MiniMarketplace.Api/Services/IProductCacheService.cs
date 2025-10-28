using MiniMarketplace.Api.DTOs.Products;

namespace MiniMarketplace.Api.Services;

public interface IProductCacheService
{
    Task<IReadOnlyList<ProductResponse>?> GetOnSaleProductsAsync(CancellationToken cancellationToken, string? tenantId = null);
    Task SetOnSaleProductsAsync(IEnumerable<ProductResponse> products, CancellationToken cancellationToken, string? tenantId = null);
    Task InvalidateOnSaleCacheAsync(CancellationToken cancellationToken, string? tenantId = null);
}

using MiniMarketplace.Api.DTOs.Products;

namespace MiniMarketplace.Api.Services;

public interface IProductCacheService
{
    Task<List<ProductResponse>?> GetOnSaleProductsAsync(CancellationToken cancellationToken, string? tenantId = null);
    Task SetOnSaleProductsAsync(List<ProductResponse> products, CancellationToken cancellationToken, string? tenantId = null);
    Task InvalidateOnSaleCacheAsync(CancellationToken cancellationToken, string? tenantId = null);
}

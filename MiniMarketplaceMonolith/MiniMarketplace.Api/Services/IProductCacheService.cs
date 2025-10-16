using MiniMarketplace.Api.DTOs.Products;

namespace MiniMarketplace.Api.Services;

public interface IProductCacheService
{
    Task<List<ProductResponse>?> GetOnSaleProductsAsync(CancellationToken cancellationToken, string? tenantId);
    Task SetOnSaleProductsAsync(List<ProductResponse> products, CancellationToken cancellationToken, string? tenantId);
    Task InvalidateOnSaleCacheAsync(CancellationToken cancellationToken);
}

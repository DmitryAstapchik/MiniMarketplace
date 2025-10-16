using Microsoft.Extensions.Caching.Distributed;
using MiniMarketplace.Api.DTOs.Products;
using System.Text.Json;

namespace MiniMarketplace.Api.Services;

public class ProductCacheService : IProductCacheService
{
    private readonly IDistributedCache _cache;
    private const string OnSaleKey = "products_on_sale";

    public ProductCacheService(IDistributedCache cache)
    {
        _cache = cache;
    }

    public async Task<List<ProductResponse>?> GetOnSaleProductsAsync(CancellationToken cancellationToken, string? tenantId = null)
    {
        var cacheKey = string.IsNullOrWhiteSpace(tenantId)
            ? OnSaleKey
            : $"{tenantId}:{OnSaleKey}";

        var cachedData = await _cache.GetStringAsync(cacheKey, cancellationToken);
        if (string.IsNullOrEmpty(cachedData)) return null;

        try
        {
            return JsonSerializer.Deserialize<List<ProductResponse>>(cachedData);
        }
        catch
        {
            await _cache.RemoveAsync(OnSaleKey, cancellationToken);
            return null;
        }
    }

    public async Task SetOnSaleProductsAsync(List<ProductResponse> products, CancellationToken cancellationToken, string? tenantId = null)
    {
        var cacheKey = string.IsNullOrWhiteSpace(tenantId)
            ? OnSaleKey
            : $"{tenantId}:{OnSaleKey}";

        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
        };

        var serialized = JsonSerializer.Serialize(products);

        await _cache.SetStringAsync(cacheKey, serialized, options, cancellationToken);
    }

    public async Task InvalidateOnSaleCacheAsync(CancellationToken cancellationToken)
    {
        await _cache.RemoveAsync(OnSaleKey, cancellationToken);
    }
}

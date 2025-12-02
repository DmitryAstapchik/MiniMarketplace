using Microsoft.Extensions.Caching.Distributed;
using MiniMarketplace.Api.DTOs.Products;
using System.Text.Json;

namespace MiniMarketplace.Api.Services;

public class ProductCacheService(IDistributedCache cache) : IProductCacheService
{
    private const string OnSaleKey = "products_on_sale";

    private static string GetCacheKey(string? tenantId)
    {
        return string.IsNullOrWhiteSpace(tenantId) ? OnSaleKey : $"{tenantId}:{OnSaleKey}";
    }

    public async Task<IReadOnlyList<ProductResponse>?> GetOnSaleProductsAsync(CancellationToken cancellationToken, string? tenantId = null)
    {
        var cacheKey = GetCacheKey(tenantId);
        var cachedData = await cache.GetStringAsync(cacheKey, cancellationToken);

        if (string.IsNullOrEmpty(cachedData)) return null;

        try
        {
            return JsonSerializer.Deserialize<IReadOnlyList<ProductResponse>>(cachedData);
        }
        catch
        {
            await cache.RemoveAsync(cacheKey, cancellationToken);
            return null;
        }
    }

    public async Task SetOnSaleProductsAsync(IEnumerable<ProductResponse> products, CancellationToken cancellationToken, string? tenantId = null)
    {
        var cacheKey = GetCacheKey(tenantId);
        var serializedData = JsonSerializer.Serialize(products);

        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
        };

        await cache.SetStringAsync(cacheKey, serializedData, options, cancellationToken);
    }

    public async Task InvalidateOnSaleCacheAsync(CancellationToken cancellationToken, string? tenantId = null)
    {
        var cacheKey = GetCacheKey(tenantId);
        await cache.RemoveAsync(cacheKey, cancellationToken);
    }
}

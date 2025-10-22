using System.Text.Json;

using Microsoft.Extensions.Caching.Distributed;

using MiniMarketplace.Api.DTOs.Products;

namespace MiniMarketplace.Api.Services;

public class ProductCacheService : IProductCacheService
{
    private readonly IDistributedCache _cache;
    private const string OnSaleKey = "products_on_sale";

    public ProductCacheService(IDistributedCache cache)
    {
        _cache = cache;
    }

    private static string GetCacheKey(string? tenantId)
    {
        return string.IsNullOrWhiteSpace(tenantId) ? OnSaleKey : $"{tenantId}:{OnSaleKey}";
    }

    public async Task<List<ProductResponse>?> GetOnSaleProductsAsync(CancellationToken cancellationToken, string? tenantId = null)
    {
        var cacheKey = GetCacheKey(tenantId);
        var cachedData = await _cache.GetStringAsync(cacheKey, cancellationToken);

        if (string.IsNullOrEmpty(cachedData)) return null;

        try
        {
            return JsonSerializer.Deserialize<List<ProductResponse>>(cachedData);
        }
        catch
        {
            await _cache.RemoveAsync(cacheKey, cancellationToken);
            return null;
        }
    }

    public async Task SetOnSaleProductsAsync(List<ProductResponse> products, CancellationToken cancellationToken, string? tenantId = null)
    {
        var cacheKey = GetCacheKey(tenantId);
        var serializedData = JsonSerializer.Serialize(products);

        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
        };

        await _cache.SetStringAsync(cacheKey, serializedData, options, cancellationToken);
    }

    public async Task InvalidateOnSaleCacheAsync(CancellationToken cancellationToken, string? tenantId = null)
    {
        var cacheKey = GetCacheKey(tenantId);
        await _cache.RemoveAsync(cacheKey, cancellationToken);
    }
}

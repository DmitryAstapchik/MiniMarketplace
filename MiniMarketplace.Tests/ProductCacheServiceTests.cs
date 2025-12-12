using FluentAssertions;
using Microsoft.Extensions.Caching.Distributed;
using MiniMarketplace.Api.DTOs.Products;
using MiniMarketplace.Api.Services;
using NSubstitute;
using System.Text;
using System.Text.Json;

namespace MiniMarketplace.Tests;

public class ProductCacheServiceTests
{
    private const string OnSaleKey = "products_on_sale";
    private readonly IDistributedCache _cache = Substitute.For<IDistributedCache>();
    private readonly ProductCacheService _service;
    private readonly CancellationToken _cancellationToken = CancellationToken.None;

    public ProductCacheServiceTests()
    {
        _service = new ProductCacheService(_cache);
    }

    [Fact]
    public async Task GetOnSaleProductsAsync_ShouldReturnNull_WhenCacheIsEmpty()
    {
        // Arrange
        _cache.GetAsync(OnSaleKey, _cancellationToken)
              .Returns(Task.FromResult<byte[]?>(null));

        // Act
        var result = await _service.GetOnSaleProductsAsync(_cancellationToken);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetOnSaleProductsAsync_ShouldReturnDeserializedData_WhenCacheIsValid()
    {
        // Arrange
        var products = new List<ProductResponse>
        {
            new(22, "name", "desc", 100m, true, "seller 1")
        };
        var json = JsonSerializer.Serialize(products);
        var bytes = Encoding.UTF8.GetBytes(json);

        _cache.GetAsync(OnSaleKey, _cancellationToken)
            .Returns(Task.FromResult<byte[]?>(bytes));

        // Act
        var result = await _service.GetOnSaleProductsAsync(_cancellationToken);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(1);
        result.Single().ProductId.Should().Be(22);
        result.Single().Name.Should().Be("name");
        result.Single().Description.Should().Be("desc");
        result.Single().Price.Should().Be(100m);
        result.Single().OnSale.Should().Be(true);
        result.Single().SellerName.Should().Be("seller 1");
    }

    [Fact]
    public async Task GetOnSaleProductsAsync_ShouldRemoveCacheAndReturnNull_WhenJsonIsInvalid()
    {
        // Arrange
        _cache.GetAsync(OnSaleKey, _cancellationToken)
              .Returns(Task.FromResult<byte[]?>(Encoding.UTF8.GetBytes("Invalid JSON")));

        // Act
        var result = await _service.GetOnSaleProductsAsync(_cancellationToken);

        // Assert
        result.Should().BeNull();
        await _cache.Received(1).RemoveAsync(OnSaleKey, _cancellationToken);
    }

    [Fact]
    public async Task SetOnSaleProductsAsync_ShouldStoreSerializedData()
    {
        // Arrange
        var products = new List<ProductResponse>
        {
            new(22, "Mouse Logitech", "desc", 100m, true, "seller 1")
        };

        // Act
        await _service.SetOnSaleProductsAsync(products, _cancellationToken);

        // Assert
        await _cache.Received(1).SetAsync(
            OnSaleKey,
            Arg.Is<byte[]>(b => Encoding.UTF8.GetString(b).Contains("Mouse Logitech")),
            Arg.Any<DistributedCacheEntryOptions>(),
            _cancellationToken
        );
    }

    [Fact]
    public async Task InvalidateOnSaleCacheAsync_ShouldCallRemoveAsync_WithCorrectKey()
    {
        // Act
        await _service.InvalidateOnSaleCacheAsync(_cancellationToken, "tenant1");

        // Assert
        await _cache.Received(1).RemoveAsync($"tenant1:{OnSaleKey}", _cancellationToken);
    }
}

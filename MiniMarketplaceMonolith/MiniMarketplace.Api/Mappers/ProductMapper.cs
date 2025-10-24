using MiniMarketplace.Api.DTOs.Products;
using MiniMarketplace.Domain.Entities;

namespace MiniMarketplace.Api.Mappers;

public static class ProductMapper
{
    public static ProductResponse ToResponse(Product product)
    {
        return new ProductResponse(
            product.Id,
            product.Name,
            product.Description,
            product.Price,
            product.Stock,
            product.OnSale,
            product.Seller!.Name
        );
    }

    public static Product ToEntity(ProductRequest request, User seller)
    {
        return new Product
        {
            Name = request.Name,
            Description = request.Description,
            Price = request.Price,
            Stock = request.Stock,
            OnSale = request.OnSale,
            SellerId = seller.Id,
            Seller = seller
        };
    }

    public static void UpdateEntity(Product product, ProductRequest request, User seller)
    {
        product.Name = request.Name;
        product.Description = request.Description;
        product.Price = request.Price;
        product.Stock = request.Stock;
        product.OnSale = request.OnSale;
        product.SellerId = seller.Id;
        product.Seller = seller;
    }
}

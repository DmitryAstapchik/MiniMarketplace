namespace MiniMarketplace.Api.DTOs.Products;
public record ProductRequest(
    string Name,
    string Description,
    decimal Price,
    int Stock,
    bool OnSale,
    int SellerId
);

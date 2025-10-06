namespace MiniMarketplace.Api.DTOs.Products;

public record ProductResponse(
    int Id,
    string Name,
    string Description,
    decimal Price,
    int Stock,
    bool OnSale,
    string SellerName
);

namespace MiniMarketplace.Api.DTOs.Products;

public record ProductResponse(
    int ProductId,
    string Name,
    string Description,
    decimal Price,
    bool OnSale,
    string SellerName
);

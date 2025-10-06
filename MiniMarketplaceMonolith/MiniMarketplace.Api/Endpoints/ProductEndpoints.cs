using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using MiniMarketplace.Domain.Interfaces;
using MiniMarketplace.Api.DTOs.Products;

namespace MiniMarketplace.Api.Endpoints;

public static class ProductEndpoints
{
    public static void MapProductEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/products")
            .WithTags("Products");

        // ✅ GET /api/products
        group.MapGet("/", async (IUnitOfWork unitOfWork, CancellationToken cancellationToken) =>
        {
            var products = await unitOfWork.Products.GetAllAsync(cancellationToken);
            if (products is null || !products.Any())
                return Results.NotFound("No products found");

            var response = products.Select(p => new ProductResponse
            (
                p.Id,
                p.Name,
                p.Description,
                p.Price,
                p.Stock,
                p.OnSale,
                p.Seller.Name
            ));

            return Results.Ok(response);
        })
        .WithName("GetAllProducts")
        .WithSummary("Returns a list of all products")
        .Produces<List<ProductResponse>>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound)
        .WithOpenApi();

        // ✅ GET /api/products/{id}
        group.MapGet("/{id:int}", async (int id, IUnitOfWork unitOfWork, CancellationToken cancellationToken) =>
        {
            var product = await unitOfWork.Products.GetByIdAsync(id, cancellationToken);
            if (product is null)
                return Results.NotFound($"Product with id {id} not found");

            var response = new ProductResponse(
                product.Id,
                product.Name,
                product.Description,
                product.Price,
                product.Stock,
                product.OnSale,
                product.Seller.Name
            );

            return Results.Ok(response);
        })
        .WithName("GetProductById")
        .WithSummary("Returns a product by its Id")
        .Produces<ProductResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound)
        .WithOpenApi();
    }
}

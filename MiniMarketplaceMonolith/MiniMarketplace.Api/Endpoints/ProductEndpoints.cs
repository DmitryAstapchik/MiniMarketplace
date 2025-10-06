using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using MiniMarketplace.Api.DTOs.Products;
using MiniMarketplace.Domain.Interfaces;

namespace MiniMarketplace.Api.Endpoints
{
    public static class ProductEndpoints
    {
        public static void MapProductEndpoints(this WebApplication app)
        {
            var group = app.MapGroup("/api/products")
                           .WithTags("Products");

            // GET /api/products
            group.MapGet("/", async (IUnitOfWork unitOfWork, CancellationToken cancellationToken) =>
            {
                var products = await unitOfWork.Products.GetAllAsync(cancellationToken);

                if (products is null || !products.Any())
                {
                    return Results.NotFound("No products found");
                }

                var response = products.Select(p => new ProductResponse
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    Price = p.Price,
                    Stock = p.Stock,
                    OnSale = p.OnSale,
                    SellerName = p.Seller.Name
                });

                return Results.Ok(response);
            })
            .WithName("GetAllProducts")
            .WithSummary("Returns a list of all products")
            .Produces<List<ProductResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .WithOpenApi();
        }
    }
}

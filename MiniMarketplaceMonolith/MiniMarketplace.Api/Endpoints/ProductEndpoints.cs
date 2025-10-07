using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using MiniMarketplace.Domain.Interfaces;
using MiniMarketplace.Api.DTOs.Products;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using MiniMarketplace.Domain.Entities;

namespace MiniMarketplace.Api.Endpoints;

public static class ProductEndpoints
{
    public static void MapProductEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/products").WithTags("Products");

        // GET /api/products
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

        // GET /api/products/{id}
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

        // POST /api/products
        group.MapPost("/",
             [Authorize(Roles = "Admin,Seller")]
             async (IUnitOfWork unitOfWork,
                    ProductRequest request,
                    ClaimsPrincipal currentUser,
                    CancellationToken cancellationToken) =>
             {
                 var userId = int.Parse(currentUser.FindFirst(ClaimTypes.NameIdentifier)!.Value);
                 var role = currentUser.FindFirst(ClaimTypes.Role)!.Value;

                 User? seller;

                 if (role == "Seller")
                 {
                     seller = await unitOfWork.Users.GetByIdAsync(userId, cancellationToken);
                     if (seller is null)
                         return Results.BadRequest("Seller not found in database");
                 }
                 else if (role == "Admin")
                 {
                     if (request.SellerId == 0)
                         return Results.BadRequest("SellerId is required for Admin and cannot be 0");

                     seller = await unitOfWork.Users.GetByIdAsync(request.SellerId, cancellationToken);
                     if (seller is null || seller.Role != "Seller")
                         return Results.BadRequest($"Seller with id {request.SellerId} not found or not a Seller");
                 }
                 else
                 {
                     return Results.Forbid();
                 }

                 var product = new Product
                 {
                     Name = request.Name,
                     Description = request.Description,
                     Price = request.Price,
                     Stock = request.Stock,
                     OnSale = request.OnSale,
                     SellerId = seller.Id,
                     Seller = seller
                 };

                 await unitOfWork.Products.AddAsync(product, cancellationToken);
                 await unitOfWork.SaveChangesAsync(cancellationToken);

                 var response = new ProductResponse(
                     product.Id,
                     product.Name,
                     product.Description,
                     product.Price,
                     product.Stock,
                     product.OnSale,
                     seller.Name
                 );

                 return Results.Created($"/api/products/{product.Id}", response);
             })
             .WithName("CreateProduct")
             .WithSummary("Creates a new product")
             .WithDescription("Accessible by Admin and Seller roles. Admin must provide SellerId; Seller creates a product under their own account.")
             .Produces<ProductResponse>(StatusCodes.Status201Created)
             .Produces(StatusCodes.Status400BadRequest)
             .Produces(StatusCodes.Status401Unauthorized)
             .Produces(StatusCodes.Status403Forbidden)
             .WithOpenApi();
    }
}

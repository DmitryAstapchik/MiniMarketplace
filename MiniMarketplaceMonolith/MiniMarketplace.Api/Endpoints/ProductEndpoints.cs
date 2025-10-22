using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using MiniMarketplace.Api.DTOs.Products;
using MiniMarketplace.Api.Mappers;
using MiniMarketplace.Api.Services;
using MiniMarketplace.Domain.Enums;
using MiniMarketplace.Domain.Interfaces;
using System.Security.Claims;

namespace MiniMarketplace.Api.Endpoints;

public static class ProductEndpoints
{
    public static void MapProductEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/products").WithTags("Products");

        // GET /api/products
        group.MapGet("/", async (IProductRepository productRepository, CancellationToken cancellationToken) =>
        {
            var products = await productRepository.GetAllAsync(cancellationToken);
            if (products is null || !products.Any())
                return Results.NotFound("No products found");

            var response = products.Select(ProductMapper.ToResponse);
            return Results.Ok(response);
        })
        .WithName("GetAllProducts")
        .WithSummary("Returns a list of all products.")
        .Produces<List<ProductResponse>>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound)
        .WithOpenApi();

        // GET /api/products/{id}
        group.MapGet("/{id:int}", async (int id, IProductRepository productRepository, CancellationToken cancellationToken) =>
        {
            var product = await productRepository.GetByIdAsync(id, cancellationToken);
            if (product is null)
                return Results.NotFound($"Product with id {id} not found");

            return Results.Ok(ProductMapper.ToResponse(product));
        })
        .WithName("GetProductById")
        .WithSummary("Returns a product by its ID.")
        .Produces<ProductResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound)
        .WithOpenApi();

        // POST /api/products
        group.MapPost("/",
        [Authorize(Roles = "Admin,Seller")]
        async (IProductRepository productRepository,
               IUserRepository userRepository,
               IUnitOfWork unitOfWork,
               ISellerResolver sellerResolver,
               ProductRequest request,
               ClaimsPrincipal currentUser,
               IProductCacheService cacheService,
               CancellationToken cancellationToken) =>
        {
            var (result, seller) = await sellerResolver.ResolveAsync(userRepository, request, currentUser, cancellationToken);
            if (result is not Ok)
                return result;

            var product = ProductMapper.ToEntity(request, seller!);
            await productRepository.AddAsync(product, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            await cacheService.InvalidateOnSaleCacheAsync(cancellationToken);

            return Results.Created($"/api/products/{product.Id}", ProductMapper.ToResponse(product));
        })
        .WithName("CreateProduct")
        .WithSummary("Creates a new product.")
        .WithDescription("Accessible by Admin and Seller roles. Admin must provide SellerId; Seller creates a product under their own account.")
        .Produces<ProductResponse>(StatusCodes.Status201Created)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .WithOpenApi();

        // PUT /api/products/{id}
        group.MapPut("/{id:int}",
        [Authorize(Roles = "Admin,Seller")]
        async (int id,
               IProductRepository productRepository,
               IUserRepository userRepository,
               IUnitOfWork unitOfWork,
               ISellerResolver sellerResolver,
               ProductRequest request,
               ClaimsPrincipal currentUser,
               IProductCacheService cacheService,
               CancellationToken cancellationToken) =>
        {
            var product = await productRepository.GetByIdAsync(id, cancellationToken);
            if (product is null)
                return Results.NotFound($"Product with id {id} not found");

            var (result, seller) = await sellerResolver.ResolveAsync(userRepository, request, currentUser, cancellationToken);
            if (result is not Ok)
                return result;

            var roleClaim = currentUser.FindFirst(ClaimTypes.Role)?.Value;
            var userIdClaim = currentUser.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdClaim, out var userId))
                return Results.Unauthorized();

            if (!Enum.TryParse<UserRole>(roleClaim, true, out var role))
                return Results.Unauthorized();

            if (role == UserRole.Seller && product.SellerId != userId)
                return Results.Forbid();

            ProductMapper.UpdateEntity(product, request, seller!);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            await cacheService.InvalidateOnSaleCacheAsync(cancellationToken);

            return Results.Ok(ProductMapper.ToResponse(product));
        })
        .WithName("UpdateProduct")
        .WithSummary("Updates an existing product.")
        .WithDescription("Accessible by Admin and Seller roles. Admin can modify SellerId; Seller can update only their own products.")
        .Produces<ProductResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound)
        .WithOpenApi();

        // DELETE /api/products/{id}
        group.MapDelete("/{id:int}",
        [Authorize(Roles = "Admin,Seller")]
        async (int id,
               IProductRepository productRepository,
               IUnitOfWork unitOfWork,
               ClaimsPrincipal currentUser,
               IProductCacheService cacheService,
               CancellationToken cancellationToken) =>
        {
            var roleClaim = currentUser.FindFirst(ClaimTypes.Role)?.Value;
            var userIdClaim = currentUser.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdClaim, out var userId))
                return Results.Unauthorized();

            if (!Enum.TryParse<UserRole>(roleClaim, true, out var role))
                return Results.Unauthorized();

            var product = await productRepository.GetByIdAsync(id, cancellationToken);
            if (product is null)
                return Results.NotFound($"Product with id {id} not found");

            if (role == UserRole.Seller && product.SellerId != userId)
                return Results.Forbid();

            await productRepository.DeleteAsync(product, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            await cacheService.InvalidateOnSaleCacheAsync(cancellationToken);

            return Results.NoContent();
        })
        .WithName("DeleteProduct")
        .WithSummary("Deletes a product by its ID.")
        .WithDescription("Accessible by Admin and Seller roles. Seller can only delete their own products.")
        .Produces(StatusCodes.Status204NoContent)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound)
        .WithOpenApi();

        group.MapGet("/on-sale", async (IProductRepository productRepository, IProductCacheService cacheService, CancellationToken cancellationToken) =>
        {
            var cached = await cacheService.GetOnSaleProductsAsync(cancellationToken);
            if (cached is not null) return Results.Ok(cached);

            var onSaleProducts = await productRepository.GetOnSaleProductsAsync(cancellationToken);
            if (onSaleProducts == null || !onSaleProducts.Any())
                return Results.NotFound("No products on sale");

            var responseProducts = onSaleProducts.Select(ProductMapper.ToResponse).ToList();
            await cacheService.SetOnSaleProductsAsync(responseProducts, cancellationToken);

            return Results.Ok(responseProducts);
        })
        .WithName("GetProductsOnSale")
        .WithSummary("Returns products on sale (OnSale = true), cached in Redis")
        .Produces<List<ProductResponse>>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound)
        .WithOpenApi();
    }
}

using Microsoft.AspNetCore.Http.HttpResults;
using MiniMarketplace.Api.Constants;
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

        group.MapGet("/", GetAllProducts)
             .WithName("GetAllProducts")
             .WithOpenApi();

        group.MapGet("/{id:int}", GetProductById)
             .WithName("GetProductById")
             .WithOpenApi();

        group.MapPost("/", CreateProduct)
             .RequireAuthorization("Admin,Seller")
             .WithName("CreateProduct")
             .WithOpenApi();

        group.MapPut("/{id:int}", UpdateProduct)
             .RequireAuthorization("Admin,Seller")
             .WithName("UpdateProduct")
             .WithOpenApi();

        group.MapDelete("/{id:int}", DeleteProduct)
             .RequireAuthorization("Admin,Seller")
             .WithName("DeleteProduct")
             .WithOpenApi();

        group.MapGet("/on-sale", GetProductsOnSale)
             .WithName("GetProductsOnSale")
             .WithOpenApi();
    }

    /// <summary>
    /// Returns a list of all products.
    /// </summary>
    /// <param name="productRepository">Repository to access products.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>200 OK with a list of <see cref="ProductResponse"/> or 404 if no products exist.</returns>
    private static async Task<IResult> GetAllProducts(IProductRepository productRepository, CancellationToken cancellationToken)
    {
        var products = await productRepository.GetAllAsync(cancellationToken);
        if (products is null || !products.Any())
            return Results.NotFound(ProductMessages.NoProductsFound);

        var response = products.Select(ProductMapper.ToResponse);
        return Results.Ok(response);
    }

    /// <summary>
    /// Returns a product by its ID.
    /// </summary>
    /// <param name="id">ID of the product.</param>
    /// <param name="productRepository">Repository to access products.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>200 OK with <see cref="ProductResponse"/> or 404 if not found.</returns>
    private static async Task<IResult> GetProductById(int id, IProductRepository productRepository, CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdAsync(id, cancellationToken);
        if (product is null)
            return Results.NotFound(string.Format(ProductMessages.ProductNotFound, id));

        return Results.Ok(ProductMapper.ToResponse(product));
    }

    /// <summary>
    /// Creates a new product. Accessible by Admin and Seller roles.
    /// Admin must provide SellerId; Seller creates a product under their own account.
    /// </summary>
    /// <param name="productRepository">Repository to add the product.</param>
    /// <param name="userRepository">Repository to resolve seller.</param>
    /// <param name="unitOfWork">Unit of work to save changes.</param>
    /// <param name="sellerResolver">Resolver to determine seller.</param>
    /// <param name="request">Product creation data.</param>
    /// <param name="currentUser">Current authenticated user.</param>
    /// <param name="cacheService">Cache service for on-sale products.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>201 Created with <see cref="ProductResponse"/> or error.</returns>
    private static async Task<IResult> CreateProduct(
        IProductRepository productRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        ISellerResolver sellerResolver,
        ProductRequest request,
        ClaimsPrincipal currentUser,
        IProductCacheService cacheService,
        CancellationToken cancellationToken)
    {
        var (result, seller) = await sellerResolver.ResolveAsync(userRepository, request, currentUser, cancellationToken);
        if (result is not Ok) return result;

        var product = ProductMapper.ToEntity(request, seller!);
        await productRepository.AddAsync(product, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cacheService.InvalidateOnSaleCacheAsync(cancellationToken);

        return Results.Created($"/api/products/{product.Id}", ProductMapper.ToResponse(product));
    }

    /// <summary>
    /// Updates an existing product. Accessible by Admin and Seller roles.
    /// Admin can modify any product; Seller can update only their own products.
    /// </summary>
    /// <param name="id">ID of the product to update.</param>
    /// <param name="productRepository">Repository to access products.</param>
    /// <param name="userRepository">Repository to resolve seller.</param>
    /// <param name="unitOfWork">Unit of work to save changes.</param>
    /// <param name="sellerResolver">Resolver to determine seller.</param>
    /// <param name="request">Product update data.</param>
    /// <param name="currentUser">Current authenticated user.</param>
    /// <param name="cacheService">Cache service for on-sale cache.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>200 OK with <see cref="ProductResponse"/> or error.</returns>
    private static async Task<IResult> UpdateProduct(
        int id,
        IProductRepository productRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        ISellerResolver sellerResolver,
        ProductRequest request,
        ClaimsPrincipal currentUser,
        IProductCacheService cacheService,
        CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdAsync(id, cancellationToken);
        if (product is null)
            return Results.NotFound(string.Format(ProductMessages.ProductNotFound, id));

        var (result, seller) = await sellerResolver.ResolveAsync(userRepository, request, currentUser, cancellationToken);
        if (result is not Ok) return result;

        if (!int.TryParse(currentUser.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId) ||
            !Enum.TryParse<UserRole>(currentUser.FindFirst(ClaimTypes.Role)?.Value, true, out var role))
            return Results.Json(
                new { Message = ProductMessages.UnauthorizedUser },
                statusCode: StatusCodes.Status401Unauthorized
            );

        if (role == UserRole.Seller && product.SellerId != userId)
            return Results.Json(
                new { Message = ProductMessages.ForbiddenSeller },
                statusCode: StatusCodes.Status403Forbidden
            );

        ProductMapper.UpdateEntity(product, request, seller!);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cacheService.InvalidateOnSaleCacheAsync(cancellationToken);

        return Results.Ok(ProductMapper.ToResponse(product));
    }

    /// <summary>
    /// Deletes a product by its ID. Accessible by Admin and Seller roles.
    /// Seller can delete only their own products.
    /// </summary>
    /// <param name="id">ID of the product to delete.</param>
    /// <param name="productRepository">Repository to access products.</param>
    /// <param name="unitOfWork">Unit of work to save changes.</param>
    /// <param name="currentUser">Current authenticated user.</param>
    /// <param name="cacheService">Cache service for on-sale cache.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>204 NoContent or error.</returns>
    private static async Task<IResult> DeleteProduct(
        int id,
        IProductRepository productRepository,
        IUnitOfWork unitOfWork,
        ClaimsPrincipal currentUser,
        IProductCacheService cacheService,
        CancellationToken cancellationToken)
    {
        if (!int.TryParse(currentUser.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId) ||
                   !Enum.TryParse<UserRole>(currentUser.FindFirst(ClaimTypes.Role)?.Value, true, out var role))
            return Results.Json(
                new { Message = ProductMessages.UnauthorizedUser },
                statusCode: StatusCodes.Status401Unauthorized
            );

        var product = await productRepository.GetByIdAsync(id, cancellationToken);
        if (product is null)
            return Results.NotFound(string.Format(ProductMessages.ProductNotFound, id));

        if (role == UserRole.Seller && product.SellerId != userId)
            return Results.Json(
                new { Message = ProductMessages.ForbiddenSeller },
                statusCode: StatusCodes.Status403Forbidden
            );

        await productRepository.DeleteAsync(product, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cacheService.InvalidateOnSaleCacheAsync(cancellationToken);

        return Results.NoContent();
    }

    /// <summary>
    /// Returns products that are on sale (OnSale = true), cached in Redis.
    /// </summary>
    /// <param name="productRepository">Repository to access products.</param>
    /// <param name="cacheService">Cache service for on-sale products.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>200 OK with list of <see cref="ProductResponse"/> or 404 if none.</returns>
    private static async Task<IResult> GetProductsOnSale(
        IProductRepository productRepository,
        IProductCacheService cacheService,
        CancellationToken cancellationToken)
    {
        var cached = await cacheService.GetOnSaleProductsAsync(cancellationToken);
        if (cached is not null) return Results.Ok(cached);

        var onSaleProducts = await productRepository.GetOnSaleProductsAsync(cancellationToken);
        if (onSaleProducts == null || !onSaleProducts.Any())
            return Results.NotFound(ProductMessages.NoProductsOnSale);

        var responseProducts = onSaleProducts.Select(ProductMapper.ToResponse);
        await cacheService.SetOnSaleProductsAsync(responseProducts, cancellationToken);

        return Results.Ok(responseProducts);
    }
}

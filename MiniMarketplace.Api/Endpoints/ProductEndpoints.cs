using Microsoft.AspNetCore.Http.HttpResults;
using MiniMarketplace.Api.Constants;
using MiniMarketplace.Api.DTOs.Products;
using MiniMarketplace.Api.Exceptions;
using MiniMarketplace.Api.Mappers;
using MiniMarketplace.Api.Middleware;
using MiniMarketplace.Api.Services;
using MiniMarketplace.Domain.Enums;
using MiniMarketplace.Domain.Interfaces;
using System.Security.Claims;

namespace MiniMarketplace.Api.Endpoints;

/// <summary>
/// Defines product-related minimal API endpoints for the MiniMarketplace application.
/// Errors are handled by the global <see cref="ErrorHandlingMiddleware"/>.
/// </summary>
public static class ProductEndpoints
{
    public static void MapProductEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/products").WithTags("Products");

        group.MapGet("/", GetAllProducts)
             .WithName("GetAllProducts");

        group.MapGet("/{id:int}", GetProductById)
             .WithName("GetProductById");

        group.MapPost("/", CreateProduct)
             .RequireAuthorization(policy => policy.RequireRole("Admin", "Seller"))
             .WithName("CreateProduct");

        group.MapPut("/{id:int}", UpdateProduct)
             .RequireAuthorization(policy => policy.RequireRole("Admin", "Seller"))
             .WithName("UpdateProduct");

        group.MapDelete("/{id:int}", DeleteProduct)
             .RequireAuthorization(policy => policy.RequireRole("Admin", "Seller"))
             .WithName("DeleteProduct");

        group.MapGet("/on-sale", GetProductsOnSale)
             .WithName("GetProductsOnSale");
    }

    /// <summary>
    /// Returns all products.
    /// </summary>
    /// <param name="productRepository">Repository for accessing products.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">List of products returned successfully.</response>
    /// <response code="500">Internal Server Error - an unexpected error occurred.</response>
    private static async Task<IResult> GetAllProducts(IProductRepository productRepository, CancellationToken cancellationToken)
    {
        var products = await productRepository.GetAllAsync(cancellationToken);
        return Results.Ok(products.Select(ProductMapper.ToResponse));
    }

    /// <summary>
    /// Returns a product by its ID.
    /// </summary>
    /// <param name="id">The ID of the product.</param>
    /// <param name="productRepository">Repository for accessing products.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">Product found and returned.</response>
    /// <response code="404">Not Found - product with the specified ID does not exist.</response>
    /// <response code="500">Internal Server Error - an unexpected error occurred.</response>
    private static async Task<IResult> GetProductById(int id, IProductRepository productRepository, CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdAsync(id, cancellationToken)
                      ?? throw new NotFoundException(string.Format(ProductMessages.ProductNotFound, id));
        return Results.Ok(ProductMapper.ToResponse(product));
    }

    /// <summary>
    /// Creates a new product. Admin must provide SellerId; Seller creates under own account.
    /// </summary>
    /// <param name="productRepository">Repository to add the product.</param>
    /// <param name="userRepository">Repository to resolve seller.</param>
    /// <param name="unitOfWork">Unit of work to save changes.</param>
    /// <param name="sellerResolver">Resolver to determine seller.</param>
    /// <param name="request">Product creation data.</param>
    /// <param name="currentUser">Current authenticated user.</param>
    /// <param name="cacheService">Cache service for on-sale products.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="201">Product created successfully.</response>
    /// <response code="400">Bad Request - invalid product data or missing seller.</response>
    /// <response code="401">Unauthorized - user is not authenticated.</response>
    /// <response code="403">Forbidden - user does not have permission to create products.</response>
    /// <response code="500">Internal Server Error - an unexpected error occurred.</response>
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

        product.Seller = seller;
        return Results.Created($"/api/products/{product.Id}", ProductMapper.ToResponse(product));
    }

    /// <summary>
    /// Updates an existing product. Admin can modify any product; Seller only own products.
    /// </summary>
    /// <param name="id">ID of the product to update.</param>
    /// <param name="productRepository">Repository for products.</param>
    /// <param name="userRepository">Repository to resolve seller.</param>
    /// <param name="unitOfWork">Unit of work.</param>
    /// <param name="sellerResolver">Resolver to determine seller.</param>
    /// <param name="request">Product update data.</param>
    /// <param name="currentUser">Current authenticated user.</param>
    /// <param name="cacheService">Cache service for on-sale products.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">Product updated successfully.</response>
    /// <response code="400">Bad Request - invalid product data or missing seller.</response>
    /// <response code="401">Unauthorized - user is not authenticated.</response>
    /// <response code="403">Forbidden - seller cannot update another seller's product.</response>
    /// <response code="404">Not Found - product with the specified ID does not exist.</response>
    /// <response code="500">Internal Server Error - an unexpected error occurred.</response>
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
        var product = await productRepository.GetByIdAsync(id, cancellationToken)
                      ?? throw new NotFoundException(string.Format(ProductMessages.ProductNotFound, id));

        var (result, seller) = await sellerResolver.ResolveAsync(userRepository, request, currentUser, cancellationToken);
        if (result is not Ok) return result;

        if (!int.TryParse(currentUser.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId) ||
            !Enum.TryParse<UserRole>(currentUser.FindFirst(ClaimTypes.Role)?.Value, true, out var role))
            throw new UnauthorizedException(ProductMessages.UnauthorizedUser);

        if (role == UserRole.Seller && product.SellerId != userId)
            throw new ForbiddenException(ProductMessages.ForbiddenSeller);

        ProductMapper.UpdateEntity(product, request, seller!);
        await productRepository.UpdateAsync(product, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cacheService.InvalidateOnSaleCacheAsync(cancellationToken);

        return Results.Ok(ProductMapper.ToResponse(product));
    }

    /// <summary>
    /// Deletes a product by ID. Admin can delete any; Seller only own products.
    /// </summary>
    /// <param name="id">Product ID.</param>
    /// <param name="productRepository">Repository for products.</param>
    /// <param name="unitOfWork">Unit of work.</param>
    /// <param name="currentUser">Current authenticated user.</param>
    /// <param name="cacheService">Cache service for on-sale products.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="204">Product deleted successfully. No content returned.</response>
    /// <response code="401">Unauthorized - user is not authenticated.</response>
    /// <response code="403">Forbidden - seller cannot delete another seller's product.</response>
    /// <response code="404">Not Found - product with the specified ID does not exist.</response>
    /// <response code="500">Internal Server Error - an unexpected error occurred.</response>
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
            throw new UnauthorizedException(ProductMessages.UnauthorizedUser);

        var product = await productRepository.GetByIdAsync(id, cancellationToken)
                      ?? throw new NotFoundException(string.Format(ProductMessages.ProductNotFound, id));

        if (role == UserRole.Seller && product.SellerId != userId)
            throw new ForbiddenException(ProductMessages.ForbiddenSeller);

        await productRepository.DeleteAsync(product, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cacheService.InvalidateOnSaleCacheAsync(cancellationToken);

        return Results.NoContent();
    }

    /// <summary>
    /// Returns products that are on sale (OnSale = true), using cache.
    /// </summary>
    /// <param name="productRepository">Repository for products.</param>
    /// <param name="cacheService">Cache service for on-sale products.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">List of on-sale products returned successfully.</response>
    /// <response code="500">Internal Server Error - an unexpected error occurred.</response>
    private static async Task<IResult> GetProductsOnSale(
        IProductRepository productRepository,
        IProductCacheService cacheService,
        CancellationToken cancellationToken)
    {
        var cached = await cacheService.GetOnSaleProductsAsync(cancellationToken);
        if (cached is not null) return Results.Ok(cached);

        var onSaleProducts = await productRepository.GetOnSaleProductsAsync(cancellationToken);
        await cacheService.SetOnSaleProductsAsync(onSaleProducts.Select(ProductMapper.ToResponse), cancellationToken);

        return Results.Ok(onSaleProducts.Select(ProductMapper.ToResponse));
    }
}

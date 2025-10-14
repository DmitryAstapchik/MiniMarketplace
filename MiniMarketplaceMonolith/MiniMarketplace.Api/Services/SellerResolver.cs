using MiniMarketplace.Api.DTOs.Products;
using MiniMarketplace.Domain.Entities;
using MiniMarketplace.Domain.Enums;
using MiniMarketplace.Domain.Interfaces;
using System.Security.Claims;

namespace MiniMarketplace.Api.Services;

public interface ISellerResolver
{
    Task<(IResult result, User? seller)> ResolveAsync(
        IUnitOfWork unitOfWork,
        ProductRequest request,
        ClaimsPrincipal user,
        CancellationToken cancellationToken);
}

public class SellerResolver : ISellerResolver
{
    public async Task<(IResult result, User? seller)> ResolveAsync(
        IUnitOfWork unitOfWork,
        ProductRequest request,
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        var userId = int.Parse(user.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var role = Enum.Parse<UserRole>(user.FindFirst(ClaimTypes.Role)!.Value);

        if (role == UserRole.Seller)
        {
            var seller = await unitOfWork.Users.GetByIdAsync(userId, cancellationToken);
            if (seller is null)
                return (Results.BadRequest("Seller not found in database"), null);

            return (Results.Ok(), seller);
        }

        if (role == UserRole.Admin)
        {
            if (request.SellerId == 0)
                return (Results.BadRequest("SellerId is required for Admin and cannot be 0"), null);

            var seller = await unitOfWork.Users.GetByIdAsync(request.SellerId, cancellationToken);
            if (seller is null || seller.Role != UserRole.Seller)
                return (Results.BadRequest($"Seller with id {request.SellerId} not found or not a Seller"), null);

            return (Results.Ok(), seller);
        }

        return (Results.Forbid(), null);
    }
}

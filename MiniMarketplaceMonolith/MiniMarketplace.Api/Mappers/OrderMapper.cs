using System.Linq.Expressions;

using MiniMarketplace.Api.DTOs.Orders;
using MiniMarketplace.Domain.Entities;

namespace MiniMarketplace.Api.Mappers;

public static class OrderMapper
{
    public static readonly Expression<Func<Order, OrderResponse>> ToDtoExpression =
       o => new OrderResponse
       {
           Id = o.Id,
           UserId = o.UserId,
           UserEmail = o.User.Email,
           UserName = o.User.Name,
           TotalAmount = o.TotalAmount,
           Status = o.Status,
           Items = o.Items.Select(i => new OrderItemResponse
           {
               ProductId = i.ProductId,
               ProductName = i.Product.Name,
               SellerName = i.Product.Seller.Name,
               Quantity = i.Quantity,
               UnitPrice = i.UnitPrice
           }).ToList()
       };
}

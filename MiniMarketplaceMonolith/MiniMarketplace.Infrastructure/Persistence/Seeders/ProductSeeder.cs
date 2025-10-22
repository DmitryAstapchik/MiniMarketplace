using System.Text.Json;

using MiniMarketplace.Domain.Entities;
using MiniMarketplace.Domain.Enums;
using MiniMarketplace.Domain.Interfaces;
using MiniMarketplace.Infrastructure.Persistence.SeedModels;

namespace MiniMarketplace.Infrastructure.Persistence.Seeders;

public static class ProductSeeder
{
    public static async Task SeedAsync(IUnitOfWork unitOfWork, string seedFilePath)
    {
        if ((await unitOfWork.Products.FindAsync(p => true)).Any()) return;

        var json = await File.ReadAllTextAsync(seedFilePath);
        var productsSeed = JsonSerializer.Deserialize<List<ProductSeed>>(json);

        if (productsSeed == null || productsSeed.Count == 0) return;

        foreach (var p in productsSeed)
        {
            var seller = await unitOfWork.Users.GetByIdAsync(p.SellerId);
            if (seller is null || seller.Role != UserRole.Seller)
            {
                Console.WriteLine($"Seller with id {p.SellerId} not found or not a seller. Skipping product {p.Name}.");
                continue;
            }

            var product = new Product
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                Price = p.Price,
                Stock = p.Stock,
                OnSale = p.OnSale,
                SellerId = seller.Id,
                Seller = seller
            };

            await unitOfWork.Products.AddAsync(product);
        }

        await unitOfWork.SaveChangesAsync();
    }
}

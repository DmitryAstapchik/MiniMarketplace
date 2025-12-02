using MiniMarketplace.Domain.Entities;
using MiniMarketplace.Domain.Enums;
using MiniMarketplace.Domain.Interfaces;
using MiniMarketplace.Infrastructure.Persistence.SeedModels;
using System.Text.Json;

namespace MiniMarketplace.Infrastructure.Persistence.Seeders;

public static class ProductSeeder
{
    public static async Task SeedAsync(
        IProductRepository productRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        string seedFilePath)
    {
        if ((await productRepository.FindAsync(p => true, default)).Any()) return;

        var json = await File.ReadAllTextAsync(seedFilePath);
        var productsSeed = JsonSerializer.Deserialize<List<ProductSeed>>(json);

        if (productsSeed == null || productsSeed.Count == 0) return;

        foreach (var p in productsSeed)
        {
            var seller = await userRepository.GetByIdAsync(p.SellerId, default);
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
                SellerId = seller.Id
            };

            await productRepository.AddAsync(product, default);
        }

        await unitOfWork.SaveChangesAsync(default);

        // Reset the identity sequence
        await unitOfWork.ExecuteSqlRawAsync(@"
            SELECT setval(
                pg_get_serial_sequence('""Products""', 'Id'),
                (SELECT COALESCE(MAX(""Id""), 0) FROM ""Products""),
                true
            );
        ", default);
    }
}

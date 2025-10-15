using MiniMarketplace.Domain.Entities;
using MiniMarketplace.Domain.Enums;
using MiniMarketplace.Domain.Interfaces;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MiniMarketplace.Infrastructure.Persistence;

public static class DbSeeder
{
    private static readonly JsonSerializerOptions options = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters =
        {
            new JsonStringEnumConverter()
        }
    };

    public static async Task SeedUsersAsync(IUnitOfWork unitOfWork, string seedFilePath)
    {
        if ((await unitOfWork.Users.FindAsync(u => true)).Any()) return;

        var json = await File.ReadAllTextAsync(seedFilePath);
        var usersData = JsonSerializer.Deserialize<List<UserSeed>>(json, options);

        if (usersData == null || usersData.Count == 0) return;

        var users = usersData.Select(u => new User
        {
            Id = u.Id,
            Email = u.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(u.Password),
            Name = u.Name,
            Role = u.Role
        }).ToList();

        foreach (var user in users)
        {
            await unitOfWork.Users.AddAsync(user);
        }

        await unitOfWork.SaveChangesAsync();
    }

    public static async Task SeedProductsAsync(IUnitOfWork unitOfWork, string seedFilePath)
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

public class UserSeed
{
    public int Id { get; set; }
    public required string Email { get; set; }
    public required string Password { get; set; }
    public required string Name { get; set; }
    public UserRole Role { get; set; } = UserRole.Customer;
}

public class ProductSeed
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Description { get; set; }
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public int SellerId { get; set; }
    public bool OnSale { get; set; }
}

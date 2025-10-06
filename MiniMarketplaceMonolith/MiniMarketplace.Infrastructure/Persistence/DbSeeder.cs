using MiniMarketplace.Domain.Entities;
using MiniMarketplace.Domain.Enums;
using MiniMarketplace.Domain.Interfaces;
using System.Text.Json;

namespace MiniMarketplace.Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedUsersAsync(IUnitOfWork unitOfWork, string seedFilePath)
    {
        if ((await unitOfWork.Users.FindAsync(u => true)).Any()) return;

        var json = await File.ReadAllTextAsync(seedFilePath);
        var usersData = JsonSerializer.Deserialize<List<UserSeed>>(json);

        if (usersData == null || usersData.Count == 0) return;

        var users = usersData.Select(u => new User
        {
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
        var products = JsonSerializer.Deserialize<List<Product>>(json);

        if (products == null || products.Count == 0) return;

        foreach (var product in products)
        {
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
    public string Role { get; set; } = UserRole.Customer.ToString();
}

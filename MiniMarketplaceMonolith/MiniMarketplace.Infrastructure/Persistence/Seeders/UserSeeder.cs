using System.Data;
using System.Text.Json;
using System.Text.Json.Serialization;

using MiniMarketplace.Domain.Entities;
using MiniMarketplace.Domain.Interfaces;
using MiniMarketplace.Infrastructure.Persistence.SeedModels;

namespace MiniMarketplace.Infrastructure.Persistence.Seeders;

public static class UserSeeder
{
    private static readonly JsonSerializerOptions options = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters =
        {
            new JsonStringEnumConverter()
        }
    };

    public static async Task SeedAsync(IUnitOfWork unitOfWork, string seedFilePath)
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
        });

        foreach (var user in users)
        {
            await unitOfWork.Users.AddAsync(user);
        }

        await unitOfWork.SaveChangesAsync();
    }
}

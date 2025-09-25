using MiniMarketplace.Domain.Entities;
using System.Text.Json;

namespace MiniMarketplace.Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedUsersAsync(AppDbContext context, string seedFilePath)
    {
        if (context.Users.Any()) return;

        var json = await File.ReadAllTextAsync(seedFilePath);
        var usersData = JsonSerializer.Deserialize<List<UserSeed>>(json);

        if (usersData == null || usersData.Count == 0) return;

        var users = usersData.Select(u => new User
        {
            Email = u.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(u.Password),
            Role = u.Role
        }).ToList();

        context.Users.AddRange(users);
        await context.SaveChangesAsync();
    }
}

public class UserSeed
{
    public string Email { get; set; } = null!;
    public string Password { get; set; } = null!;
    public string Role { get; set; } = null!;
}

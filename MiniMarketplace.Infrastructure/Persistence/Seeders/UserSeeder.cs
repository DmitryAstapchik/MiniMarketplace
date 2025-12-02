using MiniMarketplace.Domain.Entities;
using MiniMarketplace.Domain.Interfaces;
using MiniMarketplace.Infrastructure.Persistence.SeedModels;
using System.Data;
using System.Text.Json;
using System.Text.Json.Serialization;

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

    public static async Task SeedAsync(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        string seedFilePath)
    {
        if ((await userRepository.FindAsync(u => true, default)).Any()) return;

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
            await userRepository.AddAsync(user, default);
        }

        await unitOfWork.SaveChangesAsync(default);

        // Reset the identity sequence
        await unitOfWork.ExecuteSqlRawAsync(@"
            SELECT setval(
                pg_get_serial_sequence('""Users""', 'Id'),
                (SELECT COALESCE(MAX(""Id""), 0) FROM ""Users""),
                true
            );
        ", default);
    }
}

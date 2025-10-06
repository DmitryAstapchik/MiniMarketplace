using MiniMarketplace.Domain.Enums;

namespace MiniMarketplace.Domain.Entities;

public class User : BaseEntity
{
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public required string Name { get; set; }
    public string Role { get; set; } = UserRole.Customer.ToString();
}

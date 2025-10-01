using MiniMarketplace.Domain.Enums;
using MiniMarketplace.Domain.Interfaces;

namespace MiniMarketplace.Domain.Entities;

public class User : BaseEntity
{
    public string Email { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public string Role { get; set; } = UserRole.Customer.ToString();
}

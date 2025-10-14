using MiniMarketplace.Domain.Enums;
using System.ComponentModel.DataAnnotations.Schema;

namespace MiniMarketplace.Domain.Entities;

public class User : BaseEntity
{
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public required string Name { get; set; }

    [Column(TypeName = "varchar(20)")]
    public UserRole Role { get; set; } = UserRole.Customer;
}

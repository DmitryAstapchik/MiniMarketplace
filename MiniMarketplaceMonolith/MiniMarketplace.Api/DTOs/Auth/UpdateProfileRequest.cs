using System.ComponentModel.DataAnnotations;

namespace MiniMarketplace.Api.DTOs.Auth;

public class UpdateProfileRequest
{
    [EmailAddress(ErrorMessage = "Incorrect email format.")]
    public string? Email { get; set; }

    [MinLength(6, ErrorMessage = "Password must be at least 6 characters long.")]
    public string? Password { get; set; }
}

using MiniMarketplace.Domain.Constants;
using System.ComponentModel.DataAnnotations;

namespace MiniMarketplace.Api.DTOs.Auth;

public class RegisterRequest
{
    [Required(ErrorMessage = AuthMessages.EmailRequired)]
    [EmailAddress(ErrorMessage = AuthMessages.EmailInvalid)]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = AuthMessages.PasswordRequired)]
    [MinLength(6, ErrorMessage = AuthMessages.PasswordTooShort)]
    public string Password { get; set; } = null!;
}

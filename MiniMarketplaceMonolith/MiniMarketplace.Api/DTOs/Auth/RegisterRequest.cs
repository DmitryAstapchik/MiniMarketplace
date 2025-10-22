using System.ComponentModel.DataAnnotations;

using MiniMarketplace.Domain.Constants;

namespace MiniMarketplace.Api.DTOs.Auth;

public class RegisterRequest
{
    [Required(ErrorMessage = AuthMessages.EmailRequired)]
    [EmailAddress(ErrorMessage = AuthMessages.EmailInvalid)]
    public required string Email { get; set; }

    [Required(ErrorMessage = AuthMessages.PasswordRequired)]
    [MinLength(6, ErrorMessage = AuthMessages.PasswordTooShort)]
    public required string Password { get; set; }

    [Required(ErrorMessage = AuthMessages.NameRequired)]
    [MaxLength(100, ErrorMessage = AuthMessages.NameTooLong)]
    public required string Name { get; set; }
}

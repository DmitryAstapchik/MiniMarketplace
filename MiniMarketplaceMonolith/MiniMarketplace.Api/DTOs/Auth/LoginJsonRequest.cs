using System.ComponentModel.DataAnnotations;

using MiniMarketplace.Domain.Constants;

namespace MiniMarketplace.Api.DTOs.Auth;

public class LoginJsonRequest
{
    [Required(ErrorMessage = AuthMessages.EmailRequired)]
    [EmailAddress(ErrorMessage = AuthMessages.EmailInvalid)]
    public required string Email { get; set; }

    [Required(ErrorMessage = AuthMessages.PasswordRequired)]
    [MinLength(6, ErrorMessage = AuthMessages.PasswordTooShort)]
    public required string Password { get; set; }
}

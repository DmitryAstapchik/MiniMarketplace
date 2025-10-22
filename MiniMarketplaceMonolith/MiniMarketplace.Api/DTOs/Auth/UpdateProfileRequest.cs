using System.ComponentModel.DataAnnotations;

using MiniMarketplace.Domain.Constants;

namespace MiniMarketplace.Api.DTOs.Auth;

public class UpdateProfileRequest
{
    [EmailAddress(ErrorMessage = AuthMessages.EmailInvalid)]
    public string? Email { get; set; }

    [MinLength(6, ErrorMessage = AuthMessages.PasswordTooShort)]
    public string? Password { get; set; }

    [MaxLength(100, ErrorMessage = AuthMessages.NameTooLong)]
    public string? Name { get; set; }
}

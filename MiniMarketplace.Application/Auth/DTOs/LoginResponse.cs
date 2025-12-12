using MiniMarketplace.Domain.Enums;
using System.Text.Json.Serialization;

namespace MiniMarketplace.Application.Auth.DTOs;

public record LoginResponse(
        [property: JsonPropertyName("access_token")]
    string AccessToken,
    string Email,
    UserRole Role,
    string Name
);

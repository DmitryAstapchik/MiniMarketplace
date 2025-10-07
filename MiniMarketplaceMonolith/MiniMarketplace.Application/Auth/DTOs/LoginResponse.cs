namespace MiniMarketplace.Application.Auth.DTOs;

public record LoginResponse(
    string access_token,
    string Email,
    string Role,
    string Name,
    string token_type = "bearer",
    int expires_in = 3600
);

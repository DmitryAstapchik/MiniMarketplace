namespace MiniMarketplace.Application.Auth.DTOs;

public record LoginResponse(string? Token, string Email, string Role, string Name);

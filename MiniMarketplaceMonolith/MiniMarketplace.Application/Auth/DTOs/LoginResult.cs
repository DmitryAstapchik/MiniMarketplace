namespace MiniMarketplace.Application.Auth.DTOs;

public record LoginResult(string Token, string Email, string Role);

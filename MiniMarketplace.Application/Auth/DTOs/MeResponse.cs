using MiniMarketplace.Domain.Enums;

namespace MiniMarketplace.Application.Auth.DTOs;

public record MeResponse(string Email, UserRole Role, string Name);

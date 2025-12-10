using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using MiniMarketplace.Application.Common;
using MiniMarketplace.Domain.Entities;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace MiniMarketplace.Infrastructure.Services;

public class JwtTokenService(IConfiguration configuration) : IJwtTokenService
{
    private readonly IConfiguration _configuration = configuration;

    public string GenerateToken(User user)
    {
        var keyString = _configuration["Jwt:Key"];
        if (string.IsNullOrEmpty(keyString) || keyString.Length < 32)
            throw new InvalidOperationException("JWT key is missing or too short. Configure a secure, long random key.");

        var keyBytes = System.Text.Encoding.UTF8.GetBytes(keyString);
        var securityKey = new SymmetricSecurityKey(keyBytes);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        };

        var tokenLifetimeHours = int.TryParse(_configuration["Jwt:TokenLifetimeHours"], out var hours) ? hours : 2;

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddHours(tokenLifetimeHours),
            NotBefore = DateTime.UtcNow,
            Issuer = _configuration["Jwt:Issuer"],
            Audience = _configuration["Jwt:Audience"],
            SigningCredentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256)
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }
}

using BCrypt.Net;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using MiniMarketplace.Application.Auth.Commands;
using MiniMarketplace.Application.Auth.DTOs;
using MiniMarketplace.Application.Common;
using MiniMarketplace.Domain.Entities;
using MiniMarketplace.Domain.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace MiniMarketplace.Application.Auth.Handlers;

public class LoginUserHandler(IUserRepository userRepository, IConfiguration configuration) : IRequestHandler<LoginUserCommand, CommandResult<LoginResponse>>
{
    private readonly IUserRepository _userRepository = userRepository;
    private readonly IConfiguration _configuration = configuration;

    public async Task<CommandResult<LoginResponse>> Handle(LoginUserCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email);
        if (user is null)
            return CommandResult<LoginResponse>.Fail(["Invalid email or password"], ErrorType.Unauthorized);

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return CommandResult<LoginResponse>.Fail(["Invalid email or password"], ErrorType.Unauthorized);

        var token = GenerateJwtToken(user);

        var result = new LoginResponse(token, user.Email, user.Role);

        return CommandResult<LoginResponse>.Ok(result);
    }

    private string GenerateJwtToken(User user)
    {
        var key = Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!);

        var claims = new[]
        {
            new Claim(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Email, user.Email),
            new Claim("role", user.Role)
        };

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(2),
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256)
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

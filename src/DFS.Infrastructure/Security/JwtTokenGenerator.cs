using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using DFS.Application.Interfaces;
using DFS.Domain.Entities.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace DFS.Infrastructure.Security;

public sealed class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly IConfiguration _configuration;

    public JwtTokenGenerator(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public (string Token, DateTime ExpiresAtUtc) GenerateToken(User user, Organization organization)
    {
        string secret = _configuration["Jwt:SecretKey"]
            ?? "DFS-Super-Secret-Key-Change-In-Production-Min-32-Chars!";
        string issuer = _configuration["Jwt:Issuer"] ?? "DFS.Api";
        string audience = _configuration["Jwt:Audience"] ?? "DFS.Client";
        int expireMinutes = int.TryParse(_configuration["Jwt:ExpireMinutes"], out int m) ? m : 480;

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiresAt = DateTime.UtcNow.AddMinutes(expireMinutes);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim("org_id", organization.Id.ToString()),
            new Claim("org_code", organization.Code),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim("full_name", user.FullName)
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}

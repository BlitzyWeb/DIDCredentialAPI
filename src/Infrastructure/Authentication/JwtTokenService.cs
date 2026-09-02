using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using DID.Application.Interfaces;
using DID.Domain.Entities;

namespace DID.Infrastructure.Authentication;

public sealed class JwtOptions
{
    public string Issuer { get; set; } = "did-api";
    public string Audience { get; set; } = "did-api-clients";
    public string SigningKey { get; set; } = "development-only-change-me-please-32-chars";
    public int AccessTokenMinutes { get; set; } = 30;
}

public sealed class JwtTokenService(IOptions<JwtOptions> options, IClock clock) : IAccessTokenService
{
    public AccessTokenResult Create(User user)
    {
        var settings = options.Value;
        var expiresAt = clock.UtcNow.AddMinutes(settings.AccessTokenMinutes);
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.MobilePhone, user.PhoneNumber),
                new Claim(ClaimTypes.Role, "Customer")
            ],
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);
        return new AccessTokenResult(new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}

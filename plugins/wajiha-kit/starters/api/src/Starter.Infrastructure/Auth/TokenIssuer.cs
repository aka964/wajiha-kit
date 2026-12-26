using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Starter.Application.Auth;
using Starter.Domain.Users;

namespace Starter.Infrastructure.Auth;

internal sealed class TokenIssuer(IOptions<AuthOptions> options, TimeProvider clock) : ITokenIssuer
{
    private readonly JsonWebTokenHandler _handler = new() { SetDefaultTimesOnTokenCreation = false };

    public TimeSpan RefreshTokenLifetime => TimeSpan.FromDays(options.Value.RefreshTokenDays);

    public string CreateAccessToken(User user, IReadOnlyList<string> permissions)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = options.Value.Issuer,
            Audience = options.Value.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = now.AddMinutes(options.Value.AccessTokenMinutes),
            SigningCredentials = new SigningCredentials(KeyOf(options.Value), SecurityAlgorithms.HmacSha256),
            Claims = new Dictionary<string, object>
            {
                [TokenClaims.UserId] = user.Id.ToString(),
                [TokenClaims.Roles] = new[] { user.Role },
                [TokenClaims.Permissions] = permissions.ToArray(),
            },
        });
    }

    public string CreateRefreshToken() => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));

    /// <summary>The token is 256 random bits, so a fast hash is enough here. Passwords need a slow one.</summary>
    public string HashRefreshToken(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    internal static SymmetricSecurityKey KeyOf(AuthOptions options) => new(Encoding.UTF8.GetBytes(options.SigningKey));
}

/// <summary>The claim names of the access token. The frontend reads the same ones.</summary>
public static class TokenClaims
{
    public const string UserId = "sub";
    public const string Roles = "roles";
    public const string Permissions = "permissions";
}

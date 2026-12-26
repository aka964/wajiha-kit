using System.ComponentModel.DataAnnotations;

namespace Starter.Infrastructure.Auth;

/// <summary>The <c>Auth</c> section. The API does not start when it is not valid.</summary>
public sealed class AuthOptions
{
    public const string Section = "Auth";

    /// <summary>Signs the access tokens. A secret: an environment variable or a secret store, never a committed file.</summary>
    [Required, MinLength(32)]
    public string SigningKey { get; init; } = "";

    [Required]
    public string Issuer { get; init; } = "";

    [Required]
    public string Audience { get; init; } = "";

    [Range(1, 24 * 60)]
    public int AccessTokenMinutes { get; init; } = 15;

    [Range(1, 90)]
    public int RefreshTokenDays { get; init; } = 14;

    /// <summary>
    /// True: the refresh token travels only in an HttpOnly cookie that no script can read (the frontend sets
    /// <c>VITE_AUTH_REFRESH="cookie"</c>). False: it travels in the body (<c>"session"</c>).
    /// </summary>
    public bool RefreshTokenInCookie { get; init; }
}

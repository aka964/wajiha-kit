using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Starter.Application.Auth;
using Starter.Domain;
using Starter.Domain.Users;

namespace Starter.Api.Auth;

public sealed record SignInRequest
{
    /// <example>admin</example>
    [Required, StringLength(User.UsernameMaxLength), RegularExpression(TypedText.OneLine)]
    public string Username { get; init; } = "";

    /// <example>local-only</example>
    [Required, StringLength(User.PasswordMaxLength), DataType(DataType.Password)]
    public string Password { get; init; } = "";
}

public sealed record RefreshTokenRequest
{
    /// <summary>Left out when the refresh token is in the cookie.</summary>
    [StringLength(200)]
    public string? RefreshToken { get; init; }
}

public sealed record ChangePasswordRequest
{
    [Required, StringLength(User.PasswordMaxLength), DataType(DataType.Password)]
    public string CurrentPassword { get; init; } = "";

    [Required, StringLength(User.PasswordMaxLength, MinimumLength = User.PasswordMinLength), DataType(DataType.Password)]
    public string NewPassword { get; init; } = "";
}

public sealed record SignedInUser
{
    public required Guid Id { get; init; }

    /// <summary>The name used to sign in.</summary>
    /// <example>admin</example>
    public required string Username { get; init; }

    /// <summary>The name to show.</summary>
    /// <example>Admin</example>
    public required string Name { get; init; }
}

public sealed record SessionResponse
{
    /// <summary>Send it as <c>Authorization: Bearer</c>. Short-lived.</summary>
    public required string AccessToken { get; init; }

    /// <summary>Good for one refresh. Left out when it was set as a cookie.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? RefreshToken { get; init; }

    public required SignedInUser User { get; init; }

    /// <example>["admin"]</example>
    public required IReadOnlyList<string> Roles { get; init; }

    /// <summary>What the user may do, as <c>resource:action</c>.</summary>
    /// <example>["supplier:read"]</example>
    public required IReadOnlyList<string> Permissions { get; init; }

    public static SessionResponse From(Session session, bool showRefreshToken) => new()
    {
        AccessToken = session.AccessToken,
        RefreshToken = showRefreshToken ? session.RefreshToken : null,
        User = new SignedInUser { Id = session.User.Id, Username = session.User.Username, Name = session.User.Name },
        Roles = [session.User.Role],
        Permissions = session.Permissions,
    };
}

public sealed record RefreshResponse
{
    public required string AccessToken { get; init; }

    /// <summary>The next refresh token; the one just sent no longer works. Left out when it was set as a cookie.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? RefreshToken { get; init; }
}

public sealed record RenameSelfRequest
{
    /// <summary>The name to show.</summary>
    /// <example>Sara Ahmed</example>
    [Required, StringLength(User.NameMaxLength), RegularExpression(TypedText.OneLine)]
    public string DisplayName { get; init; } = "";
}

public sealed record MeResponse
{
    public required Guid UserId { get; init; }

    /// <summary>The name used to sign in.</summary>
    /// <example>admin</example>
    public required string Username { get; init; }

    /// <summary>The name to show.</summary>
    /// <example>Admin</example>
    public required string DisplayName { get; init; }

    /// <example>["admin"]</example>
    public required IReadOnlyList<string> Roles { get; init; }

    /// <summary>What the user may do, as <c>resource:action</c>.</summary>
    /// <example>["supplier:read"]</example>
    public required IReadOnlyList<string> Permissions { get; init; }
}

using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Starter.Api.Http;
using Starter.Application.Auth;
using Starter.Application.Users;
using Starter.Domain;
using Starter.Domain.Users;

namespace Starter.Api.Users;

public abstract record UserFields
{
    public const string RolePattern = $"^({Roles.Admin}|{Roles.Viewer})$";

    /// <summary>The name to show.</summary>
    /// <example>Sara Ahmed</example>
    [Required, StringLength(User.NameMaxLength), RegularExpression(TypedText.OneLine)]
    public string Name { get; init; } = "";

    /// <example>viewer</example>
    [Required, RegularExpression(RolePattern)]
    public string Role { get; init; } = "";
}

public sealed record CreateUserRequest : UserFields
{
    /// <summary>The name used to sign in. Unique, ignoring case. Cannot be changed later.</summary>
    /// <example>sara</example>
    [Required, StringLength(User.UsernameMaxLength), RegularExpression(TypedText.OneLine)]
    public string Username { get; init; } = "";

    [Required, StringLength(User.PasswordMaxLength, MinimumLength = User.PasswordMinLength), DataType(DataType.Password)]
    public string Password { get; init; } = "";
}

public sealed record UpdateUserRequest : UserFields
{
    /// <summary>False: this person can no longer sign in. Required, so leaving it out never lets someone back in.</summary>
    /// <example>true</example>
    [Required]
    public bool? IsActive { get; init; }
}

public sealed record ResetPasswordRequest
{
    [Required, StringLength(User.PasswordMaxLength, MinimumLength = User.PasswordMinLength), DataType(DataType.Password)]
    public string NewPassword { get; init; } = "";
}

public sealed record UserResponse
{
    [ReadOnly(true)]
    public required Guid Id { get; init; }

    /// <example>sara</example>
    public required string Username { get; init; }

    /// <example>Sara Ahmed</example>
    public required string Name { get; init; }

    /// <example>viewer</example>
    public required string Role { get; init; }

    /// <example>true</example>
    public required bool IsActive { get; init; }

    /// <example>2030-01-15T09:30:00+00:00</example>
    [ReadOnly(true)]
    public required DateTimeOffset CreatedAt { get; init; }

    public static UserResponse From(UserView view) => new()
    {
        Id = view.Id,
        Username = view.Username,
        Name = view.Name,
        Role = view.Role,
        IsActive = view.IsActive,
        CreatedAt = view.CreatedAt,
    };
}

public sealed record UserListQuery : PageQuery
{
    [Description("The order, as `field,direction`.")]
    [FromQuery(Name = "sort"), DefaultValue("name,asc")]
    [RegularExpression("^(username|name|createdAt),(asc|desc)$")]
    public string Sort { get; init; } = "name,asc";

    [Description("Part of the username or name, ignoring case.")]
    [FromQuery(Name = "q"), StringLength(100), RegularExpression(TypedText.OneLine)]
    public string? Search { get; init; }

    [Description("Only users with this role.")]
    [FromQuery(Name = "role"), RegularExpression(UserFields.RolePattern)]
    public string? Role { get; init; }

    [Description("Only users who can sign in, or only those who cannot.")]
    [FromQuery(Name = "isActive")]
    public bool? IsActive { get; init; }

    public UserFilter ToFilter()
    {
        var (field, descending) = ReadSort<UserSort>(Sort);
        return new UserFilter(Search, Role, IsActive, field, descending);
    }
}

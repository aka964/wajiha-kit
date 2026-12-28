namespace Starter.Application.Auth;

/// <summary>
/// Every permission, written exactly as the token and the OpenAPI document carry it: <c>resource:action</c>.
/// A new entity adds its four here and gives them to the roles below.
/// </summary>
public static class Permissions
{
    public const string SupplierRead = "supplier:read";
    public const string SupplierCreate = "supplier:create";
    public const string SupplierUpdate = "supplier:update";
    public const string SupplierDelete = "supplier:delete";

    // A user is never deleted, only stopped: earlier work keeps their name.
    public const string UserRead = "user:read";
    public const string UserCreate = "user:create";
    public const string UserUpdate = "user:update";

    public const string AuditLogRead = "audit_log:read";

    public static readonly IReadOnlyList<string> All =
        [SupplierRead, SupplierCreate, SupplierUpdate, SupplierDelete, UserRead, UserCreate, UserUpdate, AuditLogRead];
}

public static class Roles
{
    public const string Admin = "admin";
    public const string Viewer = "viewer";

    /// <summary>Every role a user can be given. The dashboard's <c>src/constants/roles.ts</c> lists the same ones.</summary>
    public static readonly IReadOnlyList<string> All = [Admin, Viewer];

    public static IReadOnlyList<string> With(string permission) =>
        [.. All.Where(role => PermissionsOf(role).Contains(permission))];

    /// <summary>What a role may do. An unknown role may do nothing.</summary>
    public static IReadOnlyList<string> PermissionsOf(string role) => role switch
    {
        Admin => Permissions.All,
        Viewer => [Permissions.SupplierRead],
        _ => [],
    };
}

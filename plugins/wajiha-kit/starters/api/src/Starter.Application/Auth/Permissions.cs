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

    public static readonly IReadOnlyList<string> All = [SupplierRead, SupplierCreate, SupplierUpdate, SupplierDelete];
}

public static class Roles
{
    public const string Admin = "admin";
    public const string Viewer = "viewer";

    /// <summary>What a role may do. An unknown role may do nothing.</summary>
    public static IReadOnlyList<string> PermissionsOf(string role) => role switch
    {
        Admin => Permissions.All,
        Viewer => [Permissions.SupplierRead],
        _ => [],
    };
}

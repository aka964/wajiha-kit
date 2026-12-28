using Starter.Application.Auth;

namespace Starter.Application.Common;

/// <param name="Name">How the change log, the notifications and the frontend name it: <c>SUPPLIER</c>.</param>
/// <param name="ReadPermission">Whoever lacks it never learns about these records, in no list, count or search.</param>
/// <param name="IsOnHome">Counted on the home page. Not for records of the system itself.</param>
public sealed record RecordType(string Name, string ReadPermission, bool IsOnHome);

/// <summary>Every kind of record that is logged, searched and counted. A new entity adds its line.</summary>
public static class RecordTypes
{
    public static readonly RecordType Supplier = new("SUPPLIER", Permissions.SupplierRead, IsOnHome: true);
    public static readonly RecordType User = new("USER", Permissions.UserRead, IsOnHome: false);

    public static readonly IReadOnlyList<RecordType> All = [Supplier, User];
}

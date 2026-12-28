using Starter.Application.Common;
using Starter.Domain.Notifications;
using Starter.Domain.Suppliers;

namespace Starter.Application.Notifications;

/// <summary>What is said to a user. Each kind has two texts in both message files (a test checks it).</summary>
public sealed record Notice(
    string Kind, IReadOnlyList<string> Arguments, NotificationLevel Level, string? RecordType = null, Guid? RecordId = null);

/// <summary>Every notice the API sends. A new one is a kind, a method, and its texts.</summary>
public static class Notices
{
    public const string PasswordResetKind = "PASSWORD_RESET";
    public const string SupplierStoppedKind = "SUPPLIER_STOPPED";

    public static readonly IReadOnlyList<string> Kinds = [PasswordResetKind, SupplierStoppedKind];

    public static Notice PasswordReset(string byName) => new(PasswordResetKind, [byName], NotificationLevel.Warning);

    public static Notice SupplierStopped(Supplier supplier) => new(
        SupplierStoppedKind, [supplier.Name], NotificationLevel.Info, RecordTypes.Supplier.Name, supplier.Id);
}

/// <summary>Adds notifications to what the use case is about to save: both are stored, or neither.</summary>
public interface INotifier
{
    void Notify(Guid userId, Notice notice);

    /// <summary>Everyone who can sign in and holds the permission, except whoever did it: they know.</summary>
    Task NotifyHoldersAsync(string permission, Notice notice, CancellationToken cancellationToken);
}

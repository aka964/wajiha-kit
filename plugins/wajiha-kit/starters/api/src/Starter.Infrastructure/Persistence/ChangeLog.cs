using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;
using Starter.Application.Common;
using Starter.Domain;
using Starter.Domain.Changes;
using Starter.Domain.Suppliers;
using Starter.Domain.Users;

namespace Starter.Infrastructure.Persistence;

/// <summary>Turns what a save is about to write into <see cref="Change"/> rows of the same save. No use case asks for it.</summary>
internal static class ChangeLog
{
    /// <summary>What a kind of record is called, and which of its fields the log leaves out or only names.</summary>
    private sealed record Rules(RecordType Type, string[] Hidden, string[] Secret);

    private static readonly string[] Always = ["CreatedAt", "UpdatedAt"];

    // A new entity adds its line. One that is missing stops the save, so none goes unlogged unseen.
    private static readonly Dictionary<Type, Rules> ByClass = new()
    {
        [typeof(Supplier)] = new(RecordTypes.Supplier, [], []),
        [typeof(User)] = new(RecordTypes.User, [nameof(User.FailedSignIns), nameof(User.LockedUntil)], [nameof(User.PasswordHash)]),
    };

    public static IReadOnlyList<Change> Of(ChangeTracker tracker, Guid? changedBy, DateTimeOffset now) =>
        [.. tracker.Entries<IRecord>()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(entry => ToChange(entry, changedBy, now))
            .OfType<Change>()];

    private static Change? ToChange(EntityEntry<IRecord> entry, Guid? changedBy, DateTimeOffset now)
    {
        var rules = ByClass.GetValueOrDefault(entry.Metadata.ClrType)
            ?? throw new InvalidOperationException($"{entry.Metadata.ClrType.Name} is an IRecord without a line in {nameof(ChangeLog)}.");
        var action = entry.State switch
        {
            EntityState.Added => ChangeAction.Create,
            EntityState.Deleted => ChangeAction.Delete,
            _ => ChangeAction.Update,
        };
        var fields = entry.Properties
            .Where(property => IsLogged(property.Metadata, rules))
            .Select(property => ToField(property, action, rules))
            .Where(field => !Equals(field.OldValue, field.NewValue))
            .ToArray();
        return fields.Length == 0 && action is ChangeAction.Update
            ? null
            : Change.Of(rules.Type.Name, entry.Entity, action, JsonSerializer.Serialize(fields, JsonSerializerOptions.Web), changedBy, now);
    }

    private static bool IsLogged(IProperty property, Rules rules) =>
        !property.IsShadowProperty() && !property.IsPrimaryKey() && !property.IsConcurrencyToken
        && !Always.Contains(property.Name) && !rules.Hidden.Contains(property.Name);

    private static LoggedField ToField(PropertyEntry property, ChangeAction action, Rules rules)
    {
        var name = JsonNamingPolicy.CamelCase.ConvertName(property.Metadata.Name);
        var oldValue = action is ChangeAction.Create ? null : property.OriginalValue;
        var newValue = action is ChangeAction.Delete ? null : property.CurrentValue;
        // That it changed is worth knowing. The value itself, even hashed, is not for a log.
        return rules.Secret.Contains(property.Metadata.Name) && !Equals(oldValue, newValue)
            ? new LoggedField(name, oldValue is null ? null : "***", newValue is null ? null : "*****")
            : new LoggedField(name, oldValue, newValue);
    }

    private sealed record LoggedField(string Field, object? OldValue, object? NewValue);
}

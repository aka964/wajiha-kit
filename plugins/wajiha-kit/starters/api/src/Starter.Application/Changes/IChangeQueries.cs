using System.Text.Json;
using Starter.Application.Common;
using Starter.Domain.Changes;

namespace Starter.Application.Changes;

public sealed record FieldChange(string Field, JsonElement? OldValue, JsonElement? NewValue);

public sealed record ChangeView(
    Guid Id,
    string RecordType,
    Guid RecordId,
    ChangeAction Action,
    Guid? ChangedBy,
    DateTimeOffset ChangedAt,
    IReadOnlyList<FieldChange> Fields);

public interface IChangeQueries
{
    /// <summary>Newest first.</summary>
    Task<PageResult<ChangeView>> ListAsync(
        string? recordType, Guid? recordId, PageRequest page, CancellationToken cancellationToken);
}

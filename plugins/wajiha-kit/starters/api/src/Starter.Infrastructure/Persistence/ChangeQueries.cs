using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Starter.Application.Changes;
using Starter.Application.Common;

namespace Starter.Infrastructure.Persistence;

internal sealed class ChangeQueries(AppDbContext db) : IChangeQueries
{
    public async Task<PageResult<ChangeView>> ListAsync(
        string? recordType, Guid? recordId, PageRequest page, CancellationToken cancellationToken)
    {
        var rows = db.Changes.AsNoTracking();
        if (recordType is not null)
        {
            rows = rows.Where(change => change.RecordType == recordType);
        }

        if (recordId is not null)
        {
            rows = rows.Where(change => change.RecordId == recordId);
        }

        var found = await rows
            .OrderByDescending(change => change.ChangedAt).ThenByDescending(change => change.Id)
            .ToPageAsync(page, cancellationToken);
        return found.Map(change => new ChangeView(
            change.Id,
            change.RecordType,
            change.RecordId,
            change.Action,
            change.ChangedBy,
            change.ChangedAt,
            JsonSerializer.Deserialize<FieldChange[]>(change.Fields, JsonSerializerOptions.Web)!));
    }
}

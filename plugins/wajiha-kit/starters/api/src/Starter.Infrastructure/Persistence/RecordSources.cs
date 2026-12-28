using Microsoft.EntityFrameworkCore;
using Starter.Application.Common;
using Starter.Application.Search;

namespace Starter.Infrastructure.Persistence;

/// <summary>What search and the counts need of a record, whatever its kind.</summary>
internal sealed class RecordRow
{
    public required Guid Id { get; init; }

    public required string Code { get; init; }

    public required string Name { get; init; }

    public required bool IsActive { get; init; }
}

/// <summary>One line per kind of record: how to read it as a <see cref="RecordRow"/>.</summary>
internal static class RecordSources
{
    private static readonly Dictionary<RecordType, Func<AppDbContext, IQueryable<RecordRow>>> ByType = new()
    {
        [RecordTypes.Supplier] = db => db.Suppliers
            .Select(row => new RecordRow { Id = row.Id, Code = row.Code, Name = row.Name, IsActive = row.IsActive }),
        [RecordTypes.User] = db => db.Users
            .Select(row => new RecordRow { Id = row.Id, Code = row.Username, Name = row.Name, IsActive = row.IsActive }),
    };

    public static IQueryable<RecordRow> Of(AppDbContext db, RecordType type) => ByType[type](db);
}

internal sealed class SearchQueries(AppDbContext db) : ISearchQueries
{
    public async Task<IReadOnlyDictionary<string, IReadOnlyList<SearchHitView>>> SearchAsync(
        IReadOnlyCollection<RecordType> types, string text, int limit, CancellationToken cancellationToken)
    {
        var pattern = LikePattern.Contains(text.Trim());
        var found = new Dictionary<string, IReadOnlyList<SearchHitView>>();
        // One after another: a context runs one query at a time.
        foreach (var type in types)
        {
            found[type.Name] = await RecordSources.Of(db, type)
                .Where(row => EF.Functions.ILike(row.Code, pattern, LikePattern.Escape)
                    || EF.Functions.ILike(row.Name, pattern, LikePattern.Escape))
                .OrderByDescending(row => row.IsActive).ThenBy(row => row.Name).ThenBy(row => row.Id)
                .Take(limit)
                .Select(row => new SearchHitView(row.Id, row.Code, row.Name, row.IsActive))
                .ToListAsync(cancellationToken);
        }

        return found;
    }
}

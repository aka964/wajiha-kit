using Microsoft.EntityFrameworkCore;
using Starter.Application.Common;
using Starter.Application.Overview;
using Starter.Domain.Changes;

namespace Starter.Infrastructure.Persistence;

internal sealed class OverviewQueries(AppDbContext db, TimeProvider clock) : IOverviewQueries
{
    private const int TrendWeeks = 12;

    public async Task<IReadOnlyDictionary<string, CountView>> CountAsync(
        IReadOnlyCollection<RecordType> types, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var names = types.Select(type => type.Name).ToArray();
        var moves = await db.Database.SqlQuery<WeeklyMove>($"""
            SELECT record_type, floor(extract(epoch FROM ({now} - changed_at)) / 604800)::int AS weeks_ago,
                   (count(*) FILTER (WHERE action = 'Create') - count(*) FILTER (WHERE action = 'Delete'))::int AS net
            FROM changes
            WHERE record_type = ANY({names}) AND action <> 'Update' AND changed_at > {now.AddDays(-7 * TrendWeeks)} AND changed_at <= {now}
            GROUP BY 1, 2
            """).ToListAsync(cancellationToken);

        var counts = new Dictionary<string, CountView>();
        foreach (var type in types)
        {
            var value = await RecordSources.Of(db, type).CountAsync(cancellationToken);
            // Back from now: before a week in which 3 were added there were 3 fewer.
            var trend = new int[TrendWeeks];
            var total = value;
            for (var weeksAgo = 0; weeksAgo < TrendWeeks; weeksAgo++)
            {
                trend[^(weeksAgo + 1)] = Math.Max(0, total);
                total -= moves.Where(move => move.RecordType == type.Name && move.WeeksAgo == weeksAgo).Sum(move => move.Net);
            }

            counts[type.Name] = new CountView(value, trend);
        }

        return counts;
    }

    public async Task<IReadOnlyList<ActivityDayView>> ActivityAsync(
        IReadOnlyCollection<RecordType> types, int days, CancellationToken cancellationToken)
    {
        var zone = clock.LocalTimeZone.Id;
        var first = clock.Today().AddDays(1 - days);
        var names = types.Select(type => type.Name).ToArray();
        var rows = await db.Database.SqlQuery<DayCount>($"""
            SELECT (changed_at AT TIME ZONE {zone})::date AS day,
                   (count(*) FILTER (WHERE action = 'Create'))::int AS created,
                   (count(*) FILTER (WHERE action = 'Update'))::int AS updated
            FROM changes
            WHERE record_type = ANY({names}) AND changed_at >= {first}::timestamp AT TIME ZONE {zone}
            GROUP BY 1
            """).ToDictionaryAsync(row => row.Day, cancellationToken);
        return [.. Enumerable.Range(0, days)
            .Select(first.AddDays)
            .Select(day => rows.TryGetValue(day, out var row)
                ? new ActivityDayView(day, row.Created, row.Updated)
                : new ActivityDayView(day, 0, 0))];
    }

    public async Task<IReadOnlyList<RecentChangeView>> RecentAsync(
        IReadOnlyCollection<RecordType> types, int limit, CancellationToken cancellationToken)
    {
        var names = types.Select(type => type.Name).ToArray();
        return await db.Changes.AsNoTracking()
            .Where(change => names.Contains(change.RecordType))
            .OrderByDescending(change => change.ChangedAt).ThenByDescending(change => change.Id)
            .Take(limit)
            .Select(change => new RecentChangeView(
                change.Id, change.RecordType, change.RecordId, change.RecordName, change.Action, change.ChangedAt))
            .ToListAsync(cancellationToken);
    }

    private sealed record WeeklyMove(string RecordType, int WeeksAgo, int Net);

    private sealed record DayCount(DateOnly Day, int Created, int Updated);
}

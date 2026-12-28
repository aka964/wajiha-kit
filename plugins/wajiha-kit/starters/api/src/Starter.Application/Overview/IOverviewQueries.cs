using Starter.Application.Common;
using Starter.Domain.Changes;

namespace Starter.Application.Overview;

/// <param name="Trend">The total at the end of each of the last weeks. The last one is now.</param>
public sealed record CountView(int Value, IReadOnlyList<int> Trend);

public sealed record ActivityDayView(DateOnly Date, int Created, int Updated);

public sealed record RecentChangeView(
    Guid Id, string RecordType, Guid RecordId, string RecordName, ChangeAction Action, DateTimeOffset At);

/// <summary>The home page. Everything counts only the kinds of record it is asked for: those the user may read.</summary>
public interface IOverviewQueries
{
    Task<IReadOnlyDictionary<string, CountView>> CountAsync(
        IReadOnlyCollection<RecordType> types, CancellationToken cancellationToken);

    /// <summary>One row per day, today last, in the users' time zone. A day without changes is there too.</summary>
    Task<IReadOnlyList<ActivityDayView>> ActivityAsync(
        IReadOnlyCollection<RecordType> types, int days, CancellationToken cancellationToken);

    Task<IReadOnlyList<RecentChangeView>> RecentAsync(
        IReadOnlyCollection<RecordType> types, int limit, CancellationToken cancellationToken);
}

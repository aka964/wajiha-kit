using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Starter.Api.Auth;
using Starter.Application.Common;
using Starter.Application.Overview;
using Starter.Domain.Changes;

namespace Starter.Api.Shell;

/// <summary>A total and how it moved.</summary>
public sealed record KpiCard
{
    /// <example>12</example>
    public required int Value { get; init; }

    /// <summary>The total a week ago.</summary>
    /// <example>10</example>
    public required int PreviousValue { get; init; }

    /// <summary>Null when there was nothing a week ago.</summary>
    /// <example>20</example>
    public required double? ChangePercent { get; init; }

    /// <summary>The total at the end of each of the last 12 weeks. The last one is now.</summary>
    public required IReadOnlyList<int> Trend { get; init; }

    public static KpiCard From(CountView view) => new()
    {
        Value = view.Value,
        PreviousValue = view.Trend[^2],
        ChangePercent = Percent.Of(view.Trend[^2], view.Value),
        Trend = view.Trend,
    };
}

/// <summary>One card per kind of record. A card is null when the caller may not read that kind.</summary>
public sealed record OverviewSummaryResponse
{
    public required DateTimeOffset GeneratedAt { get; init; }

    public required KpiCard? Suppliers { get; init; }
}

public sealed record ActivityDayResponse
{
    /// <example>2030-01-15</example>
    public required DateOnly Date { get; init; }

    public required int Created { get; init; }

    public required int Updated { get; init; }
}

public sealed record ActivityResponse
{
    public required DateOnly From { get; init; }

    public required DateOnly To { get; init; }

    public required int Created { get; init; }

    public required int Updated { get; init; }

    /// <summary>The second half of the period against the first. Null when nothing happened in the first.</summary>
    public required double? ChangePercent { get; init; }

    public required IReadOnlyList<ActivityDayResponse> Days { get; init; }
}

public sealed record RecentChangeResponse
{
    public required Guid Id { get; init; }

    /// <example>supplier</example>
    public required string Resource { get; init; }

    public required Guid RecordId { get; init; }

    /// <summary>The record's name at that moment, so a deleted one still has it.</summary>
    /// <example>Northwind Paper</example>
    public required string Name { get; init; }

    /// <summary><c>created</c>, <c>updated</c> or <c>deleted</c>.</summary>
    /// <example>updated</example>
    public required string Action { get; init; }

    public required DateTimeOffset At { get; init; }
}

/// <summary>The home page. Every answer covers only what the caller may read, so it needs no permission of its own.</summary>
[ApiController]
[Route("v1/overview")]
[Tags("Overview")]
public sealed class OverviewController(IOverviewQueries queries, TimeProvider clock) : ControllerBase
{
    /// <summary>Totals</summary>
    [HttpGet("summary", Name = "getOverviewSummary")]
    public async Task<OverviewSummaryResponse> Summary(CancellationToken cancellationToken)
    {
        var counts = await queries.CountAsync(Types(), cancellationToken);
        return new OverviewSummaryResponse
        {
            GeneratedAt = clock.GetUtcNow(),
            Suppliers = CardOf(counts, RecordTypes.Supplier),
        };
    }

    /// <summary>Records created and updated per day</summary>
    /// <remarks>Days are those of the users' time zone. Today is the last one.</remarks>
    [HttpGet("activity", Name = "getOverviewActivity")]
    public async Task<ActivityResponse> Activity(
        [FromQuery, Range(2, 90), DefaultValue(30), Description("How many days, today included.")] int days = 30,
        CancellationToken cancellationToken = default)
    {
        var rows = await queries.ActivityAsync(Types(), days, cancellationToken);
        var half = rows.Count / 2;
        return new ActivityResponse
        {
            From = rows[0].Date,
            To = rows[^1].Date,
            Created = rows.Sum(row => row.Created),
            Updated = rows.Sum(row => row.Updated),
            ChangePercent = Percent.Of(
                rows.Take(half).Sum(row => row.Created + row.Updated), rows.Skip(half).Sum(row => row.Created + row.Updated)),
            Days = [.. rows.Select(row => new ActivityDayResponse { Date = row.Date, Created = row.Created, Updated = row.Updated })],
        };
    }

    /// <summary>The latest changes</summary>
    [HttpGet("recent", Name = "getOverviewRecent")]
    public async Task<IReadOnlyList<RecentChangeResponse>> Recent(
        [FromQuery, Range(1, 20), DefaultValue(6), Description("How many.")] int limit = 6,
        CancellationToken cancellationToken = default)
    {
        var rows = await queries.RecentAsync(Types(), limit, cancellationToken);
        return [.. rows.Select(row => new RecentChangeResponse
        {
            Id = row.Id,
            Resource = row.RecordType.ToLowerInvariant(),
            RecordId = row.RecordId,
            Name = row.RecordName,
            Action = row.Action switch
            {
                ChangeAction.Create => "created",
                ChangeAction.Delete => "deleted",
                _ => "updated",
            },
            At = row.At,
        })];
    }

    private RecordType[] Types() => [.. User.ReadableTypes().Where(type => type.IsOnHome)];

    private static KpiCard? CardOf(IReadOnlyDictionary<string, CountView> counts, RecordType type) =>
        counts.TryGetValue(type.Name, out var count) ? KpiCard.From(count) : null;
}

internal static class Percent
{
    public static double? Of(int before, int after) => before == 0 ? null : Math.Round((after - before) * 100.0 / before, 1);
}

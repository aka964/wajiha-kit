namespace Starter.Infrastructure;

/// <summary>The system's clock, with the time zone of the users instead of the server's.</summary>
public class ZonedClock(TimeZoneInfo zone) : TimeProvider
{
    public const string Setting = "TimeZone";

    public override TimeZoneInfo LocalTimeZone => zone;

    /// <summary>A missing or misspelled zone stops the start: guessing one would move every day by some hours.</summary>
    public static TimeZoneInfo ZoneOf(string? id) =>
        !string.IsNullOrWhiteSpace(id) && TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone)
            ? zone
            : throw new InvalidOperationException($"{Setting} must name a time zone, such as \"Asia/Baghdad\". It is \"{id}\".");
}

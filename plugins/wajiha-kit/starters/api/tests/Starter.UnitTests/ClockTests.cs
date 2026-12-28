using Starter.Application.Common;
using Starter.Infrastructure;

namespace Starter.UnitTests;

public class ClockTests
{
    /// <summary>At 21:30 UTC it is already the next day in Baghdad, whatever zone the server is in.</summary>
    [Theory]
    [InlineData("Asia/Baghdad", "2030-01-16")]
    [InlineData("UTC", "2030-01-15")]
    [InlineData("America/New_York", "2030-01-15")]
    public void Today_IsTheDayWhereTheUsersAre(string zone, string expected) =>
        Assert.Equal(DateOnly.ParseExact(expected, "O"), new StoppedClock(ZonedClock.ZoneOf(zone)).Today());

    private sealed class StoppedClock(TimeZoneInfo zone) : ZonedClock(zone)
    {
        public override DateTimeOffset GetUtcNow() => new(2030, 1, 15, 21, 30, 0, TimeSpan.Zero);
    }
}

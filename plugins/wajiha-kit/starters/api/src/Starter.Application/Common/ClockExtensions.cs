namespace Starter.Application.Common;

public static class ClockExtensions
{
    /// <summary>
    /// Today where the users are: the <c>TimeZone</c> setting, never the server's own zone. Every rule about a day ("due
    /// today", "overdue") asks this. An instant is still <c>GetUtcNow()</c>.
    /// </summary>
    public static DateOnly Today(this TimeProvider clock) => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
}

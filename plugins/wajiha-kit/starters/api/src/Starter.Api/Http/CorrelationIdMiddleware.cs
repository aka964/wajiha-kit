using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Starter.Api.Http;

/// <summary>
/// Gives every request one id: the caller's when it sent a well-formed one, else the trace id. It is in every log line of
/// the request and in the <c>X-Correlation-Id</c> response header, so a user's error report leads to the log.
/// </summary>
public sealed partial class CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
{
    public const string Header = "X-Correlation-Id";

    public async Task InvokeAsync(HttpContext context)
    {
        var sent = context.Request.Headers[Header].ToString();
        var id = WellFormed().IsMatch(sent)
            ? sent
            : Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N");
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[Header] = id;
            return Task.CompletedTask;
        });

        using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = id }))
        {
            await next(context);
        }
    }

    /// <summary>What the caller sends ends up in the logs, so nothing but these characters gets in.</summary>
    [GeneratedRegex(@"\A[A-Za-z0-9_-]{8,64}\z")]
    private static partial Regex WellFormed();
}

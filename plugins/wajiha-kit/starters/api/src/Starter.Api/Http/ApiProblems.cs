using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Localization;
using Starter.Domain;

namespace Starter.Api.Http;

/// <summary>
/// The one error body: problem details (RFC 9457) with a stable <c>code</c> and, for field messages, <c>errors</c>.
/// Every failure goes through here, whoever produced it: a rule, the model validation, the sign-in check or a bug.
/// </summary>
public static class ApiProblems
{
    /// <summary>The kind of a refusal decides its status, here and nowhere else.</summary>
    public static int StatusOf(ErrorKind kind) => kind switch
    {
        ErrorKind.Invalid => StatusCodes.Status400BadRequest,
        ErrorKind.Unauthenticated => StatusCodes.Status401Unauthorized,
        ErrorKind.NotFound => StatusCodes.Status404NotFound,
        ErrorKind.Conflict => StatusCodes.Status409Conflict,
        ErrorKind.Stale => StatusCodes.Status412PreconditionFailed,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    /// <summary>The code of a failure that has no code of its own.</summary>
    public static string CodeOf(int status) => status switch
    {
        400 => ErrorCodes.ValidationFailed,
        401 => ErrorCodes.Unauthenticated,
        403 => ErrorCodes.Forbidden,
        404 => ErrorCodes.NotFound,
        405 => ErrorCodes.MethodNotAllowed,
        412 => ErrorCodes.StaleVersion,
        413 => ErrorCodes.PayloadTooLarge,
        415 => ErrorCodes.UnsupportedMediaType,
        429 => ErrorCodes.TooManyRequests,
        _ => ErrorCodes.Unexpected,
    };

    /// <summary>Fills what the framework's problem details leave open. Runs for every problem body the API writes.</summary>
    public static void Complete(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;
        var status = problem.Status ?? context.HttpContext.Response.StatusCode;
        var code = problem.Extensions.TryGetValue("code", out var own) && own is string text ? text : CodeOf(status);
        problem.Status = status;
        problem.Type = "about:blank";
        problem.Title = Microsoft.AspNetCore.WebUtilities.ReasonPhrases.GetReasonPhrase(status);
        problem.Detail = Messages(context.HttpContext)[code];
        problem.Extensions["code"] = code;
        problem.Extensions.Remove("traceId");
    }

    /// <summary>A request that does not fit its model: a missing field, a value out of range, broken JSON.</summary>
    public static IActionResult InvalidModel(ActionContext context)
    {
        var messages = Messages(context.HttpContext);
        var errors = new Dictionary<string, string[]>();
        foreach (var (key, entry) in context.ModelState)
        {
            if (entry.Errors.Count == 0)
            {
                continue;
            }

            // The JSON reader names a field "$.isActive"; everything else already uses the name in the request. An error
            // about the body as a whole blames no field, and "detail" says enough.
            var field = key.StartsWith("$.", StringComparison.Ordinal) ? key[2..] : key;
            if (field is not ("" or "$" or "request"))
            {
                errors[field] = [.. entry.Errors.Select(error => MessageOf(error, messages)).Distinct()];
            }
        }

        return new ProblemResult(StatusCodes.Status400BadRequest, ErrorCodes.ValidationFailed, errors);
    }

    public static IStringLocalizer Messages(HttpContext context) =>
        context.RequestServices.GetRequiredService<IStringLocalizer<Messages>>();

    // The JSON reader's own text names .NET types; the user gets a sentence instead.
    private static string MessageOf(ModelError error, IStringLocalizer messages) =>
        error.Exception is JsonException || error.ErrorMessage is "" || error.ErrorMessage.Contains("JSON", StringComparison.Ordinal)
            ? messages["InvalidValue"]
            : error.ErrorMessage;

    /// <summary>Writes the problem through the framework's service, so <see cref="Complete"/> runs for it too.</summary>
    public static async Task WriteAsync(
        HttpContext context, int status, string code, IReadOnlyDictionary<string, string[]>? errors = null)
    {
        var problem = new ProblemDetails { Status = status, Extensions = { ["code"] = code } };
        if (errors is { Count: > 0 })
        {
            problem.Extensions["errors"] = errors;
        }

        context.Response.StatusCode = status;
        await context.RequestServices.GetRequiredService<IProblemDetailsService>()
            .WriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = problem });
    }

    private sealed class ProblemResult(int status, string code, IReadOnlyDictionary<string, string[]> errors) : IActionResult
    {
        public Task ExecuteResultAsync(ActionContext context) => WriteAsync(context.HttpContext, status, code, errors);
    }
}

/// <summary>Turns an expected refusal into its answer, and anything else into a 500 that says nothing internal.</summary>
public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        switch (exception)
        {
            case DomainException refusal:
                var errors = refusal.Field is null
                    ? null
                    : new Dictionary<string, string[]>
                    {
                        [refusal.Field] = [ApiProblems.Messages(httpContext)[refusal.Code]],
                    };
                await ApiProblems.WriteAsync(httpContext, ApiProblems.StatusOf(refusal.Kind), refusal.Code, errors);
                return true;

            case BadHttpRequestException bad:
                await ApiProblems.WriteAsync(httpContext, bad.StatusCode, ApiProblems.CodeOf(bad.StatusCode));
                return true;

            // The caller left: nobody reads the answer, and it is not our failure.
            case OperationCanceledException when httpContext.RequestAborted.IsCancellationRequested:
                httpContext.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
                return true;

            default:
                logger.LogError(exception, "Unhandled failure in {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
                await ApiProblems.WriteAsync(
                    httpContext, StatusCodes.Status500InternalServerError, ErrorCodes.Unexpected);
                return true;
        }
    }
}

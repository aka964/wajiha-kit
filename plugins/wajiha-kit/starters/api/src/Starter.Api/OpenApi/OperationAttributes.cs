using System.Text.Json.Serialization;

namespace Starter.Api.OpenApi;

/// <summary>
/// A refusal this operation can answer with, for the document. The 400 of an invalid request, the 401 and the 403 are
/// added by themselves.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class FailsWithAttribute(int status, string code, string? field = null) : Attribute
{
    public int Status { get; } = status;

    public string Code { get; } = code;

    public string? Field { get; } = field;
}

/// <summary>The success answer carries the record's version in <c>ETag</c>.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class HasEntityTagAttribute : Attribute;

/// <summary>The operation honours <c>If-Match</c>.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class AcceptsIfMatchAttribute : Attribute;

// ApiProblems writes this body; the type exists so the document can describe it.
/// <summary>Every failure has this body.</summary>
public sealed record ApiProblem
{
    /// <example>about:blank</example>
    public required string Type { get; init; }

    /// <summary>The status in words.</summary>
    public required string Title { get; init; }

    /// <summary>The HTTP status.</summary>
    public required int Status { get; init; }

    /// <summary>Safe to show, in the language of <c>Accept-Language</c>.</summary>
    public required string Detail { get; init; }

    /// <summary>Stable: branch on this, never on the texts.</summary>
    public required string Code { get; init; }

    /// <summary>Messages per field, keyed as in the request. Left out when no field is to blame.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyDictionary<string, string[]>? Errors { get; init; }
}

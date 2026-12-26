namespace Starter.Domain;

/// <summary>What kind of refusal it is. The API layer maps each kind to one HTTP status, in one place.</summary>
public enum ErrorKind
{
    Invalid,
    Unauthenticated,
    NotFound,
    Conflict,
    Stale,
}

/// <summary>
/// An expected refusal: a rule said no. <paramref name="code"/> is part of the published contract, and is also the key
/// of the message shown to the user. <paramref name="field"/> is the request field to blame, spelled as in the body.
/// </summary>
public sealed class DomainException(ErrorKind kind, string code, string? field = null) : Exception(code)
{
    public ErrorKind Kind { get; } = kind;

    public string Code { get; } = code;

    public string? Field { get; } = field;
}

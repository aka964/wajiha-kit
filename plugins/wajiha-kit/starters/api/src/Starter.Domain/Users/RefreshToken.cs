namespace Starter.Domain.Users;

/// <summary>
/// One use of a session. Each refresh spends one token and issues the next one of the same <see cref="SessionId"/>.
/// Only the hash is kept, so a copy of the table signs nobody in.
/// </summary>
public sealed class RefreshToken
{
    private RefreshToken()
    {
    }

    public Guid Id { get; private set; }

    public Guid SessionId { get; private set; }

    public Guid UserId { get; private set; }

    public string TokenHash { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset? SpentAt { get; private set; }

    public static RefreshToken Issue(
        Guid userId, Guid sessionId, string tokenHash, DateTimeOffset now, TimeSpan lifetime) => new()
        {
            Id = Guid.CreateVersion7(now),
            SessionId = sessionId,
            UserId = userId,
            TokenHash = tokenHash,
            CreatedAt = now,
            ExpiresAt = now + lifetime,
        };
}

namespace Starter.Domain.Notifications;

public enum NotificationLevel
{
    Info,
    Success,
    Warning,
    Danger,
}

/// <summary>
/// Something one user should know. It keeps what happened, not a sentence: the text is written in the language of whoever
/// reads it, from <c>NOTICE_{Kind}</c> and <c>NOTICE_{Kind}_TEXT</c> in the message files.
/// </summary>
public sealed class Notification
{
    public const int KindMaxLength = 50;

    private Notification()
    {
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public string Kind { get; private set; } = null!;

    /// <summary>What fills <c>{0}</c>, <c>{1}</c> in the text: names, never a sentence.</summary>
    public IReadOnlyList<string> Arguments { get; private set; } = [];

    public NotificationLevel Level { get; private set; }

    /// <summary>The record a click opens, when there is one.</summary>
    public string? RecordType { get; private set; }

    public Guid? RecordId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? ReadAt { get; private set; }

    public static Notification For(
        Guid userId,
        string kind,
        IReadOnlyList<string> arguments,
        NotificationLevel level,
        string? recordType,
        Guid? recordId,
        DateTimeOffset now) => new()
        {
            Id = Guid.CreateVersion7(now),
            UserId = userId,
            Kind = kind,
            Arguments = arguments,
            Level = level,
            RecordType = recordType,
            RecordId = recordId,
            CreatedAt = now,
        };
}

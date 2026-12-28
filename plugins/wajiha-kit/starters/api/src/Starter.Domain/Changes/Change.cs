namespace Starter.Domain.Changes;

public enum ChangeAction
{
    Create,
    Update,
    Delete,
}

/// <summary>One saved change of one record: who, when, and each field before and after. Written once, never changed.</summary>
public sealed class Change
{
    public const int RecordTypeMaxLength = 50;
    public const int RecordNameMaxLength = 255;

    private Change()
    {
    }

    public Guid Id { get; private set; }

    public string RecordType { get; private set; } = null!;

    public Guid RecordId { get; private set; }

    public string RecordName { get; private set; } = null!;

    public ChangeAction Action { get; private set; }

    /// <summary>Null when no person did it: the first start, a job.</summary>
    public Guid? ChangedBy { get; private set; }

    public DateTimeOffset ChangedAt { get; private set; }

    /// <summary>A JSON array of <c>{ field, oldValue, newValue }</c>.</summary>
    public string Fields { get; private set; } = null!;

    public static Change Of(
        string recordType, IRecord record, ChangeAction action, string fields, Guid? changedBy, DateTimeOffset now) => new()
        {
            Id = Guid.CreateVersion7(now),
            RecordType = recordType,
            RecordId = record.Id,
            RecordName = record.RecordName.Length <= RecordNameMaxLength ? record.RecordName : record.RecordName[..RecordNameMaxLength],
            Action = action,
            ChangedBy = changedBy,
            ChangedAt = now,
            Fields = fields,
        };
}

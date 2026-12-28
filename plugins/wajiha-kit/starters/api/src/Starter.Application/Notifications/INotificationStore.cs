using Starter.Application.Common;
using Starter.Domain.Notifications;

namespace Starter.Application.Notifications;

public sealed record NotificationView(
    Guid Id,
    string Kind,
    IReadOnlyList<string> Arguments,
    NotificationLevel Level,
    string? RecordType,
    Guid? RecordId,
    DateTimeOffset CreatedAt,
    bool IsRead);

/// <summary>A user's own notifications: every operation takes their id, and someone else's do not exist.</summary>
public interface INotificationStore
{
    /// <summary>Newest first.</summary>
    Task<PageResult<NotificationView>> ListAsync(Guid userId, PageRequest page, CancellationToken cancellationToken);

    Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Reading one twice is fine. False when this user has no such notification.</summary>
    Task<bool> MarkReadAsync(Guid userId, Guid id, DateTimeOffset now, CancellationToken cancellationToken);
}

using Microsoft.EntityFrameworkCore;
using Starter.Application.Auth;
using Starter.Application.Common;
using Starter.Application.Notifications;
using Starter.Domain.Notifications;

namespace Starter.Infrastructure.Persistence;

internal sealed class NotificationStore(AppDbContext db, ICaller caller, TimeProvider clock) : INotificationStore, INotifier
{
    public void Notify(Guid userId, Notice notice) => db.Notifications.Add(Notification.For(
        userId, notice.Kind, notice.Arguments, notice.Level, notice.RecordType, notice.RecordId, clock.GetUtcNow()));

    public async Task NotifyHoldersAsync(string permission, Notice notice, CancellationToken cancellationToken)
    {
        var roles = Roles.With(permission);
        var userIds = await db.Users
            .Where(user => user.IsActive && roles.Contains(user.Role) && user.Id != caller.UserId)
            .Select(user => user.Id)
            .ToListAsync(cancellationToken);
        userIds.ForEach(userId => Notify(userId, notice));
    }

    public Task<PageResult<NotificationView>> ListAsync(Guid userId, PageRequest page, CancellationToken cancellationToken) =>
        db.Notifications.AsNoTracking()
            .Where(notification => notification.UserId == userId)
            .OrderByDescending(notification => notification.CreatedAt).ThenByDescending(notification => notification.Id)
            .Select(notification => new NotificationView(
                notification.Id,
                notification.Kind,
                notification.Arguments,
                notification.Level,
                notification.RecordType,
                notification.RecordId,
                notification.CreatedAt,
                notification.ReadAt != null))
            .ToPageAsync(page, cancellationToken);

    public Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken) =>
        db.Notifications.CountAsync(notification => notification.UserId == userId && notification.ReadAt == null, cancellationToken);

    public async Task<bool> MarkReadAsync(Guid userId, Guid id, DateTimeOffset now, CancellationToken cancellationToken) =>
        await db.Notifications
            .Where(notification => notification.Id == id && notification.UserId == userId)
            .ExecuteUpdateAsync(
                set => set.SetProperty(notification => notification.ReadAt, notification => notification.ReadAt ?? now),
                cancellationToken) == 1;
}

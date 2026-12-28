using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Starter.Domain.Changes;
using Starter.Domain.Notifications;
using Starter.Domain.Users;

namespace Starter.Infrastructure.Persistence;

internal sealed class ChangeConfiguration : IEntityTypeConfiguration<Change>
{
    public void Configure(EntityTypeBuilder<Change> builder)
    {
        builder.HasKey(change => change.Id);
        builder.Property(change => change.RecordType).HasMaxLength(Change.RecordTypeMaxLength);
        builder.Property(change => change.RecordName).HasMaxLength(Change.RecordNameMaxLength);
        builder.Property(change => change.Action).HasConversion<string>().HasMaxLength(10);
        builder.Property(change => change.Fields).HasColumnType("jsonb");

        // The log of one record, the home page's latest, and its counts by day.
        builder.HasIndex(change => new { change.RecordType, change.RecordId, change.ChangedAt });
        builder.HasIndex(change => new { change.ChangedAt, change.RecordType });
    }
}

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.HasKey(notification => notification.Id);
        builder.Property(notification => notification.Kind).HasMaxLength(Notification.KindMaxLength);
        builder.Property(notification => notification.Level).HasConversion<string>().HasMaxLength(10);
        builder.Property(notification => notification.RecordType).HasMaxLength(Change.RecordTypeMaxLength);
        builder.HasIndex(notification => new { notification.UserId, notification.CreatedAt });
        builder.HasOne<User>().WithMany().HasForeignKey(notification => notification.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

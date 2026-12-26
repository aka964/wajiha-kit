using Microsoft.EntityFrameworkCore;
using Starter.Application.Auth;
using Starter.Domain.Users;

namespace Starter.Infrastructure.Persistence;

internal sealed class UserRepository(AppDbContext db) : IUserRepository
{
    public Task<User?> FindByUsernameAsync(string username, CancellationToken cancellationToken)
    {
        var key = username.ToLowerInvariant();
        return db.Users.AsNoTracking().FirstOrDefaultAsync(
            user => EF.Property<string>(user, "UsernameKey") == key, cancellationToken);
    }

    public Task<User?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        db.Users.FirstOrDefaultAsync(user => user.Id == id, cancellationToken);

    public Task CountFailedSignInAsync(Guid id, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var lockedUntil = now + User.LockDuration;
        return db.Users.Where(user => user.Id == id).ExecuteUpdateAsync(
            set => set
                .SetProperty(
                    user => user.LockedUntil,
                    user => user.FailedSignIns + 1 >= User.MaxFailedSignIns ? lockedUntil : user.LockedUntil)
                .SetProperty(
                    user => user.FailedSignIns,
                    user => user.FailedSignIns + 1 >= User.MaxFailedSignIns ? 0 : user.FailedSignIns + 1),
            cancellationToken);
    }

    public Task ClearFailedSignInsAsync(Guid id, CancellationToken cancellationToken) =>
        db.Users.Where(user => user.Id == id).ExecuteUpdateAsync(
            set => set.SetProperty(user => user.FailedSignIns, 0), cancellationToken);
}

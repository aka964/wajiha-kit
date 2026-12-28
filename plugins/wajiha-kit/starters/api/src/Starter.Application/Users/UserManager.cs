using Starter.Application.Auth;
using Starter.Domain;
using Starter.Domain.Users;

namespace Starter.Application.Users;

/// <summary>
/// Checks who gives access to others against the database, not against their token: a token outlives a lost role by some
/// minutes, long enough to make a new administrator.
/// </summary>
public sealed class UserManager(IUserRepository users)
{
    /// <summary>Holds the manager's row until the transaction ends, so two administrators cannot stop each other at once.</summary>
    public async Task CheckAsync(Guid managerId, CancellationToken cancellationToken) =>
        Check(await users.LockAsync(managerId, cancellationToken));

    /// <summary>The same, and loads the user to change. Rows are locked in one order, so two requests never wait in a circle.</summary>
    /// <exception cref="DomainException">The manager lost their access, or no user has this id.</exception>
    public async Task<(User Manager, User User)> LoadAsync(Guid managerId, Guid userId, CancellationToken cancellationToken)
    {
        var isManagerFirst = managerId.CompareTo(userId) <= 0;
        var first = await users.LockAsync(isManagerFirst ? managerId : userId, cancellationToken);
        var second = managerId == userId
            ? first
            : await users.LockAsync(isManagerFirst ? userId : managerId, cancellationToken);
        var (manager, user) = isManagerFirst ? (first, second) : (second, first);
        return (Check(manager), user ?? throw new DomainException(ErrorKind.NotFound, ErrorCodes.UserNotFound));
    }

    private static User Check(User? manager) =>
        manager is { IsActive: true } && Roles.PermissionsOf(manager.Role).Contains(Permissions.UserUpdate)
            ? manager
            : throw new DomainException(ErrorKind.Unauthenticated, ErrorCodes.Unauthenticated);
}

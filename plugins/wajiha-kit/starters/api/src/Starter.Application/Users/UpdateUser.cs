using Starter.Application.Auth;
using Starter.Application.Common;
using Starter.Domain;

namespace Starter.Application.Users;

/// <summary>Changes a user's name and access. New access starts with a new sign-in: their open sessions end.</summary>
public sealed class UpdateUser(UserManager manager, IRefreshTokenRepository refreshTokens, IUnitOfWork unitOfWork)
{
    public Task HandleAsync(
        Guid managerId,
        Guid id,
        string name,
        string role,
        bool isActive,
        uint? expectedVersion,
        CancellationToken cancellationToken) =>
        unitOfWork.InTransactionAsync(
            async () =>
            {
                var (_, user) = await manager.LoadAsync(managerId, id, cancellationToken);
                if (expectedVersion is { } version && version != user.Version)
                {
                    throw new DomainException(ErrorKind.Stale, ErrorCodes.StaleVersion);
                }

                user.Rename(name);
                if (user.ChangeAccess(CreateUser.KnownRole(role), isActive))
                {
                    if (id == managerId)
                    {
                        // Also why an active administrator always remains: nobody can be the last one and leave.
                        throw new DomainException(ErrorKind.Conflict, ErrorCodes.CannotChangeOwnAccess);
                    }

                    await refreshTokens.EndAllSessionsAsync(id, cancellationToken);
                }

                await unitOfWork.SaveChangesAsync(cancellationToken);
                return id;
            },
            cancellationToken);
}

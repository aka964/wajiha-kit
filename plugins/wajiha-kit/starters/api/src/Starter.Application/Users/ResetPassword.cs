using Starter.Application.Auth;
using Starter.Application.Common;
using Starter.Domain;

namespace Starter.Application.Users;

/// <summary>Gives a user a new password and ends their open sessions.</summary>
public sealed class ResetPassword(
    UserManager manager, IRefreshTokenRepository refreshTokens, IPasswordHasher passwords, IUnitOfWork unitOfWork)
{
    public Task HandleAsync(Guid managerId, Guid id, string newPassword, CancellationToken cancellationToken)
    {
        if (id == managerId)
        {
            // A copied access token must not be enough to take an account over: one's own needs the current password.
            throw new DomainException(ErrorKind.Conflict, ErrorCodes.CannotResetOwnPassword);
        }

        return unitOfWork.InTransactionAsync(
            async () =>
            {
                var user = await manager.LoadAsync(managerId, id, cancellationToken);
                user.ReplacePassword(passwords.Hash(newPassword));
                await refreshTokens.EndAllSessionsAsync(id, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return id;
            },
            cancellationToken);
    }
}

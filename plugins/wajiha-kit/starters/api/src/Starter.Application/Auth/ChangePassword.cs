using Starter.Application.Common;
using Starter.Domain;

namespace Starter.Application.Auth;

/// <summary>Replaces the password and ends every session of the user, this one included.</summary>
public sealed class ChangePassword(
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    IPasswordHasher passwords,
    IUnitOfWork unitOfWork)
{
    public Task HandleAsync(
        Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken) =>
        unitOfWork.InTransactionAsync(
            () => ReplaceAsync(userId, currentPassword, newPassword, cancellationToken), cancellationToken);

    private async Task<Guid> ReplaceAsync(
        Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken)
    {
        var user = await users.LockAsync(userId, cancellationToken);
        if (user is not { IsActive: true })
        {
            throw new DomainException(ErrorKind.Unauthenticated, ErrorCodes.Unauthenticated);
        }

        if (!passwords.Verify(user.PasswordHash, currentPassword))
        {
            throw new DomainException(ErrorKind.Invalid, ErrorCodes.WrongCurrentPassword, "currentPassword");
        }

        await refreshTokens.EndAllSessionsAsync(userId, cancellationToken);
        user.ReplacePassword(passwords.Hash(newPassword));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return userId;
    }
}

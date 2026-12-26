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
    public async Task HandleAsync(
        Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken)
    {
        var user = await users.FindAsync(userId, cancellationToken);
        if (user is not { IsActive: true })
        {
            throw new DomainException(ErrorKind.Unauthenticated, ErrorCodes.Unauthenticated);
        }

        if (!passwords.Verify(user.PasswordHash, currentPassword))
        {
            throw new DomainException(ErrorKind.Invalid, ErrorCodes.WrongCurrentPassword, "currentPassword");
        }

        // Sessions first: if the save then fails, the user signs in again with the old password. The other order could
        // leave a stolen session alive after the password changed.
        await refreshTokens.EndAllSessionsAsync(userId, cancellationToken);
        user.ReplacePassword(passwords.Hash(newPassword));
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

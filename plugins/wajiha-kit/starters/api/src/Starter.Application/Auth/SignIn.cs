using Starter.Application.Common;
using Starter.Domain;
using Starter.Domain.Users;

namespace Starter.Application.Auth;

public sealed record Session(
    string AccessToken, string RefreshToken, User User, IReadOnlyList<string> Permissions);

public sealed class SignIn(
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    IPasswordHasher passwords,
    ITokenIssuer tokens,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task<Session> HandleAsync(string username, string password, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var user = await users.FindByUsernameAsync(username.Trim(), cancellationToken);
        var isRightPassword = passwords.Verify(user?.PasswordHash, password);

        // An unknown user, a wrong password, a paused and a disabled account get one answer: it reveals nothing.
        if (user is null || !user.CanSignIn(now))
        {
            throw Refused();
        }

        if (!isRightPassword)
        {
            await users.CountFailedSignInAsync(user.Id, now, cancellationToken);
            throw Refused();
        }

        return await unitOfWork.InTransactionAsync(
            () => StartSessionAsync(user.Id, user.PasswordHash, now, cancellationToken), cancellationToken);
    }

    private async Task<Session> StartSessionAsync(
        Guid userId, string checkedHash, DateTimeOffset now, CancellationToken cancellationToken)
    {
        // Checking a password takes a while. What was replaced, stopped or paused meanwhile starts no session.
        var user = await users.LockAsync(userId, cancellationToken);
        if (user is null || user.PasswordHash != checkedHash || !user.CanSignIn(now))
        {
            throw Refused();
        }

        if (user.FailedSignIns > 0)
        {
            await users.ClearFailedSignInsAsync(user.Id, cancellationToken);
        }

        await refreshTokens.DeleteExpiredAsync(user.Id, now, cancellationToken);
        var refreshToken = tokens.CreateRefreshToken();
        refreshTokens.Add(RefreshToken.Issue(
            user.Id, Guid.CreateVersion7(now), tokens.HashRefreshToken(refreshToken), now, tokens.RefreshTokenLifetime));
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var permissions = Roles.PermissionsOf(user.Role);
        return new Session(tokens.CreateAccessToken(user, permissions), refreshToken, user, permissions);
    }

    private static DomainException Refused() => new(ErrorKind.Unauthenticated, ErrorCodes.InvalidCredentials);
}

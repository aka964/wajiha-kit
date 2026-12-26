using Starter.Domain;
using Starter.Domain.Users;

namespace Starter.Application.Auth;

/// <summary>
/// Spends a refresh token and issues the next one. A token that was already spent means it was copied, so the whole
/// session ends and both holders sign in again.
/// </summary>
public sealed class RefreshSession(
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    ITokenIssuer tokens,
    TimeProvider clock)
{
    public async Task<Session> HandleAsync(string? refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(refreshToken))
        {
            throw Refused();
        }

        var now = clock.GetUtcNow();
        var current = await refreshTokens.FindAsync(tokens.HashRefreshToken(refreshToken), cancellationToken);
        if (current is null || current.ExpiresAt <= now)
        {
            throw Refused();
        }

        var user = await users.FindAsync(current.UserId, cancellationToken);
        var next = tokens.CreateRefreshToken();
        var replacement = RefreshToken.Issue(
            current.UserId, current.SessionId, tokens.HashRefreshToken(next), now, tokens.RefreshTokenLifetime);
        if (user is not { IsActive: true }
            || !await refreshTokens.TryReplaceAsync(current, replacement, cancellationToken))
        {
            await refreshTokens.EndSessionAsync(current.SessionId, cancellationToken);
            throw Refused();
        }

        var permissions = Roles.PermissionsOf(user.Role);
        return new Session(tokens.CreateAccessToken(user, permissions), next, user, permissions);
    }

    private static DomainException Refused() => new(ErrorKind.Unauthenticated, ErrorCodes.InvalidRefreshToken);
}

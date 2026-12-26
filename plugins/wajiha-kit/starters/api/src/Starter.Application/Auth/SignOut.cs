namespace Starter.Application.Auth;

public sealed class SignOut(IRefreshTokenRepository refreshTokens, ITokenIssuer tokens)
{
    /// <summary>Ends the session of this token. An unknown token is already signed out, which is not an error.</summary>
    public async Task HandleAsync(string? refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(refreshToken))
        {
            return;
        }

        var current = await refreshTokens.FindAsync(tokens.HashRefreshToken(refreshToken), cancellationToken);
        if (current is not null)
        {
            await refreshTokens.EndSessionAsync(current.SessionId, cancellationToken);
        }
    }
}

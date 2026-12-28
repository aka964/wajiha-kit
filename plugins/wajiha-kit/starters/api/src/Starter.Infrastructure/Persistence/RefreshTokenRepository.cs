using Microsoft.EntityFrameworkCore;
using Starter.Application.Auth;
using Starter.Domain.Users;

namespace Starter.Infrastructure.Persistence;

internal sealed class RefreshTokenRepository(AppDbContext db) : IRefreshTokenRepository
{
    public void Add(RefreshToken token) => db.RefreshTokens.Add(token);

    public Task<RefreshToken?> FindAsync(string tokenHash, CancellationToken cancellationToken) =>
        db.RefreshTokens.AsNoTracking().FirstOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);

    public async Task<bool> TryReplaceAsync(RefreshToken spent, RefreshToken replacement, CancellationToken cancellationToken)
    {
        var spentRows = await db.RefreshTokens
            .Where(token => token.Id == spent.Id && token.SpentAt == null)
            .ExecuteUpdateAsync(set => set.SetProperty(token => token.SpentAt, replacement.CreatedAt), cancellationToken);
        if (spentRows == 0)
        {
            return false;
        }

        db.RefreshTokens.Add(replacement);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public Task DeleteExpiredAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken) =>
        db.RefreshTokens
            .Where(token => token.UserId == userId && token.ExpiresAt <= now)
            .ExecuteDeleteAsync(cancellationToken);

    public Task EndSessionAsync(Guid sessionId, CancellationToken cancellationToken) =>
        db.RefreshTokens.Where(token => token.SessionId == sessionId).ExecuteDeleteAsync(cancellationToken);

    public Task EndAllSessionsAsync(Guid userId, CancellationToken cancellationToken) =>
        db.RefreshTokens.Where(token => token.UserId == userId).ExecuteDeleteAsync(cancellationToken);
}

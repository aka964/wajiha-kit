using Starter.Domain.Users;

namespace Starter.Application.Auth;

public interface IUserRepository
{
    void Add(User user);

    /// <summary>
    /// Reads the user as it is now and holds its row until the transaction ends. Everything that starts, continues or ends
    /// a session takes this lock first, so a password change and a sign-in never pass each other.
    /// </summary>
    Task<User?> LockAsync(Guid id, CancellationToken cancellationToken);

    Task<User?> FindByUsernameAsync(string username, CancellationToken cancellationToken);

    Task<User?> FindAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Counts a wrong password in the database itself, so parallel guesses are all counted.</summary>
    Task CountFailedSignInAsync(Guid id, DateTimeOffset now, CancellationToken cancellationToken);

    Task ClearFailedSignInsAsync(Guid id, CancellationToken cancellationToken);
}

public interface IRefreshTokenRepository
{
    void Add(RefreshToken token);

    Task<RefreshToken?> FindAsync(string tokenHash, CancellationToken cancellationToken);

    /// <summary>Spends one token and stores the next. False, with nothing stored, when it was already spent or ended.</summary>
    Task<bool> TryReplaceAsync(RefreshToken spent, RefreshToken replacement, CancellationToken cancellationToken);

    Task DeleteExpiredAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken);

    Task EndSessionAsync(Guid sessionId, CancellationToken cancellationToken);

    Task EndAllSessionsAsync(Guid userId, CancellationToken cancellationToken);
}

public interface IPasswordHasher
{
    string Hash(string password);

    /// <summary>With no hash (no such user) it does the same work and answers false, so timing reveals nothing.</summary>
    bool Verify(string? hash, string password);
}

public interface ITokenIssuer
{
    TimeSpan RefreshTokenLifetime { get; }

    string CreateAccessToken(User user, IReadOnlyList<string> permissions);

    string CreateRefreshToken();

    string HashRefreshToken(string token);
}

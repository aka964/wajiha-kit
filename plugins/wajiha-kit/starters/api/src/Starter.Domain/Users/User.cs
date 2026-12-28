namespace Starter.Domain.Users;

/// <summary>Someone who can sign in.</summary>
public sealed class User : IRecord
{
    public const int UsernameMaxLength = 100;
    public const int NameMaxLength = 150;
    public const int PasswordMinLength = 10;
    public const int PasswordMaxLength = 128;

    /// <summary>Wrong passwords in a row before the account pauses, and for how long.</summary>
    public const int MaxFailedSignIns = 5;
    public static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(5);

    private User()
    {
    }

    public Guid Id { get; private set; }

    public string Username { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    string IRecord.RecordName => Name;

    public string PasswordHash { get; private set; } = null!;

    public string Role { get; private set; } = null!;

    public bool IsActive { get; private set; }

    public int FailedSignIns { get; private set; }

    public DateTimeOffset? LockedUntil { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public uint Version { get; private set; }

    public static User Register(string username, string name, string role, string passwordHash, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(now),
        Username = username.Trim(),
        Name = name.Trim(),
        Role = role,
        PasswordHash = passwordHash,
        IsActive = true,
        CreatedAt = now,
    };

    public bool CanSignIn(DateTimeOffset now) => IsActive && (LockedUntil is null || LockedUntil <= now);

    public void Rename(string name) => Name = name.Trim();

    /// <summary>Decides what this person may do. True when something changed, so their open sessions must end.</summary>
    public bool ChangeAccess(string role, bool isActive)
    {
        var isChange = (Role, IsActive) != (role, isActive);
        (Role, IsActive) = (role, isActive);
        return isChange;
    }

    public void ReplacePassword(string passwordHash) => PasswordHash = passwordHash;
}

namespace Starter.Application.Users;

public sealed record DirectoryEntry(Guid Id, string Name, string Username);

/// <summary>Names of users, for whoever is signed in: who changed a record, whom to choose. Nothing else about them.</summary>
public interface IDirectoryQueries
{
    /// <summary>Stopped users too: earlier work keeps their name. An unknown id is left out.</summary>
    Task<IReadOnlyList<DirectoryEntry>> ResolveAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken);

    /// <summary>Only users who can sign in.</summary>
    Task<IReadOnlyList<DirectoryEntry>> SearchAsync(string? text, int limit, CancellationToken cancellationToken);
}

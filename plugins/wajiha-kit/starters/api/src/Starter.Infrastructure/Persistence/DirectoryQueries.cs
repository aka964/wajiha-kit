using Microsoft.EntityFrameworkCore;
using Starter.Application.Users;

namespace Starter.Infrastructure.Persistence;

internal sealed class DirectoryQueries(AppDbContext db) : IDirectoryQueries
{
    public async Task<IReadOnlyList<DirectoryEntry>> ResolveAsync(
        IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken) =>
        await db.Users.AsNoTracking()
            .Where(user => userIds.Contains(user.Id))
            .Select(user => new DirectoryEntry(user.Id, user.Name, user.Username))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<DirectoryEntry>> SearchAsync(string? text, int limit, CancellationToken cancellationToken)
    {
        var pattern = LikePattern.Contains(text?.Trim() ?? "");
        return await db.Users.AsNoTracking()
            .Where(user => user.IsActive
                && (EF.Functions.ILike(user.Name, pattern, LikePattern.Escape)
                    || EF.Functions.ILike(user.Username, pattern, LikePattern.Escape)))
            .OrderBy(user => user.Name).ThenBy(user => user.Id)
            .Take(limit)
            .Select(user => new DirectoryEntry(user.Id, user.Name, user.Username))
            .ToListAsync(cancellationToken);
    }
}

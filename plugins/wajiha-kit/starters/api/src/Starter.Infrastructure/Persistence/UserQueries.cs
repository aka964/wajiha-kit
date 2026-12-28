using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Starter.Application.Common;
using Starter.Application.Users;
using Starter.Domain;
using Starter.Domain.Users;

namespace Starter.Infrastructure.Persistence;

internal sealed class UserQueries(AppDbContext db) : IUserQueries
{
    private static readonly Expression<Func<User, UserView>> ToView = user => new UserView(
        user.Id, user.Username, user.Name, user.Role, user.IsActive, user.CreatedAt, user.Version);

    public Task<PageResult<UserView>> ListAsync(UserFilter filter, PageRequest page, CancellationToken cancellationToken)
    {
        var rows = db.Users.AsNoTracking();
        if (filter.Role is { } role)
        {
            rows = rows.Where(user => user.Role == role);
        }

        if (filter.IsActive is { } isActive)
        {
            rows = rows.Where(user => user.IsActive == isActive);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = LikePattern.Contains(filter.Search.Trim());
            rows = rows.Where(user =>
                EF.Functions.ILike(user.Username, pattern, LikePattern.Escape)
                || EF.Functions.ILike(user.Name, pattern, LikePattern.Escape));
        }

        var sorted = filter.Sort switch
        {
            UserSort.Username => rows.OrderBy(user => user.Username, filter.Descending),
            UserSort.CreatedAt => rows.OrderBy(user => user.CreatedAt, filter.Descending),
            _ => rows.OrderBy(user => user.Name, filter.Descending),
        };
        return (filter.Descending ? sorted.ThenByDescending(row => row.Id) : sorted.ThenBy(row => row.Id))
            .Select(ToView)
            .ToPageAsync(page, cancellationToken);
    }

    public async Task<UserView> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Users.AsNoTracking().Where(row => row.Id == id).Select(ToView).FirstOrDefaultAsync(cancellationToken)
        ?? throw new DomainException(ErrorKind.NotFound, ErrorCodes.UserNotFound);
}

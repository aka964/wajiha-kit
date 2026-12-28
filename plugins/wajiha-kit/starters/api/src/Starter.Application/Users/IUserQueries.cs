using Starter.Application.Common;

namespace Starter.Application.Users;

/// <summary>What a screen shows about a user. Never the password's hash.</summary>
public sealed record UserView(
    Guid Id, string Username, string Name, string Role, bool IsActive, DateTimeOffset CreatedAt, uint Version);

public enum UserSort
{
    Username,
    Name,
    CreatedAt,
}

/// <param name="Search">Matches username or name, ignoring case.</param>
public sealed record UserFilter(string? Search, string? Role, bool? IsActive, UserSort Sort, bool Descending);

public interface IUserQueries
{
    Task<PageResult<UserView>> ListAsync(UserFilter filter, PageRequest page, CancellationToken cancellationToken);

    /// <exception cref="Domain.DomainException">No user has this id.</exception>
    Task<UserView> GetAsync(Guid id, CancellationToken cancellationToken);
}

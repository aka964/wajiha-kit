using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Starter.Application.Common;

namespace Starter.Infrastructure.Persistence;

internal static class QueryExtensions
{
    public static IOrderedQueryable<T> OrderBy<T, TKey>(
        this IQueryable<T> rows, Expression<Func<T, TKey>> key, bool descending) =>
        descending ? rows.OrderByDescending(key) : rows.OrderBy(key);

    /// <summary>Counts and reads the page from the same filtered query. A page past the end has no rows and the real total.</summary>
    public static async Task<PageResult<T>> ToPageAsync<T>(
        this IQueryable<T> rows, PageRequest page, CancellationToken cancellationToken)
    {
        var total = await rows.CountAsync(cancellationToken);
        var items = page.Offset < total
            ? await rows.Skip(page.Offset).Take(page.PageSize).ToListAsync(cancellationToken)
            : [];
        return new PageResult<T>(items, total, page.Page, page.PageSize);
    }
}

/// <summary>Turns what a user typed into a LIKE pattern in which <c>%</c> and <c>_</c> are plain characters.</summary>
internal static class LikePattern
{
    public const string Escape = @"\";

    public static string Contains(string text) =>
        $"%{text.Replace(@"\", @"\\", StringComparison.Ordinal)
            .Replace("%", @"\%", StringComparison.Ordinal)
            .Replace("_", @"\_", StringComparison.Ordinal)}%";
}

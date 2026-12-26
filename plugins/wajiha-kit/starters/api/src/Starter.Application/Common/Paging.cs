namespace Starter.Application.Common;

/// <summary>Which page of a list. <see cref="Page"/> starts at 1. The API has already refused values out of range.</summary>
public sealed record PageRequest(int Page, int PageSize)
{
    public const int MaxPage = 1_000_000;
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 100;

    public int Offset => (Page - 1) * PageSize;
}

/// <summary>One page of a list. <see cref="Total"/> counts every row that matches the filter, before paging.</summary>
public sealed record PageResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize)
{
    public PageResult<TOther> Map<TOther>(Func<T, TOther> map) => new([.. Items.Select(map)], Total, Page, PageSize);
}

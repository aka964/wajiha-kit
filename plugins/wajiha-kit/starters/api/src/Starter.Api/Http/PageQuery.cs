using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Starter.Application.Common;

namespace Starter.Api.Http;

/// <summary>The paging parameters of every list. A list adds its own sort and filters by inheriting from this.</summary>
public abstract record PageQuery
{
    [Description("The page, starting at 1. A page past the end is empty, not an error.")]
    [FromQuery(Name = "page"), Range(1, PageRequest.MaxPage), DefaultValue(1)]
    public int Page { get; init; } = 1;

    [Description("Rows per page.")]
    [FromQuery(Name = "pageSize"), Range(1, PageRequest.MaxPageSize), DefaultValue(PageRequest.DefaultPageSize)]
    public int PageSize { get; init; } = PageRequest.DefaultPageSize;

    public PageRequest ToPageRequest() => new(Page, PageSize);

    /// <summary>Reads <c>name,asc</c>. The pattern on the parameter has already refused anything else.</summary>
    protected static (TSort Field, bool Descending) ReadSort<TSort>(string sort)
        where TSort : struct, Enum
    {
        var comma = sort.IndexOf(',', StringComparison.Ordinal);
        return (Enum.Parse<TSort>(sort[..comma], ignoreCase: true), sort[(comma + 1)..] is "desc");
    }
}

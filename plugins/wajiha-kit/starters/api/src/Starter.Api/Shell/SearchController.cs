using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Starter.Api.Auth;
using Starter.Application.Common;
using Starter.Application.Search;
using Starter.Domain;

namespace Starter.Api.Shell;

public sealed record SearchHit
{
    public required Guid Id { get; init; }

    /// <example>SUP-001</example>
    public required string Code { get; init; }

    /// <example>Northwind Paper</example>
    public required string Name { get; init; }

    public required bool IsActive { get; init; }
}

/// <summary>One list per kind of record, empty when nothing matches or the caller may not read that kind.</summary>
public sealed record SearchResponse
{
    public required IReadOnlyList<SearchHit> Suppliers { get; init; }

    public required IReadOnlyList<SearchHit> Users { get; init; }
}

[ApiController]
[Route("v1/search")]
[Tags("Search")]
public sealed class SearchController(ISearchQueries queries) : ControllerBase
{
    /// <summary>Search everything</summary>
    /// <remarks>The first few records of each kind whose code or name holds the text, ignoring case.</remarks>
    [HttpGet(Name = "search")]
    public async Task<SearchResponse> Search(
        [FromQuery, Required, StringLength(100), RegularExpression(TypedText.OneLine), Description("The text.")] string q,
        [FromQuery, Range(1, 20), DefaultValue(5), Description("How many of each kind.")] int limit = 5,
        CancellationToken cancellationToken = default)
    {
        var found = await queries.SearchAsync(User.ReadableTypes(), q, limit, cancellationToken);
        return new SearchResponse
        {
            Suppliers = HitsOf(found, RecordTypes.Supplier),
            Users = HitsOf(found, RecordTypes.User),
        };
    }

    private static SearchHit[] HitsOf(IReadOnlyDictionary<string, IReadOnlyList<SearchHitView>> found, RecordType type) =>
        found.TryGetValue(type.Name, out var hits)
            ? [.. hits.Select(hit => new SearchHit { Id = hit.Id, Code = hit.Code, Name = hit.Name, IsActive = hit.IsActive })]
            : [];
}

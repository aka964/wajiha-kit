using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Starter.Application.Users;
using Starter.Domain;

namespace Starter.Api.Shell;

public sealed record DirectoryResolveRequest
{
    /// <summary>At most 100.</summary>
    [Required, MaxLength(100)]
    public IReadOnlyList<Guid> UserIds { get; init; } = [];
}

public sealed record DirectoryEntryResponse
{
    public required Guid Id { get; init; }

    /// <example>Sara Ahmed</example>
    public required string Name { get; init; }

    /// <summary>Tells two people of one name apart: the user name.</summary>
    /// <example>sara</example>
    public required string Subtitle { get; init; }

    public static DirectoryEntryResponse From(DirectoryEntry entry) => new()
    {
        Id = entry.Id,
        Name = entry.Name,
        Subtitle = entry.Username,
    };
}

/// <summary>Names of users, for every signed-in user. What an account may do stays in <c>/v1/users</c>.</summary>
[ApiController]
[Route("v1/directory")]
[Tags("Directory")]
public sealed class DirectoryController(IDirectoryQueries queries) : ControllerBase
{
    /// <summary>Names for ids</summary>
    /// <remarks>An unknown id is left out of the answer.</remarks>
    [HttpPost("resolve", Name = "resolveDirectory")]
    public async Task<IReadOnlyList<DirectoryEntryResponse>> Resolve(
        DirectoryResolveRequest request, CancellationToken cancellationToken) =>
        [.. (await queries.ResolveAsync(request.UserIds, cancellationToken)).Select(DirectoryEntryResponse.From)];

    /// <summary>Find a user to choose</summary>
    [HttpGet("search", Name = "searchDirectory")]
    public async Task<IReadOnlyList<DirectoryEntryResponse>> Search(
        [FromQuery, StringLength(100), RegularExpression(TypedText.OneLine), Description("Part of the name or user name.")] string? q,
        [FromQuery, Range(1, 50), DefaultValue(20), Description("How many.")] int limit = 20,
        CancellationToken cancellationToken = default) =>
        [.. (await queries.SearchAsync(q, limit, cancellationToken)).Select(DirectoryEntryResponse.From)];
}

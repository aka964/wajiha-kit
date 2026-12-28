using Microsoft.AspNetCore.Mvc;

namespace Starter.Api.Shell;

public sealed record WorkspaceResponse
{
    /// <example>Starter</example>
    public required string Name { get; init; }

    /// <summary>A short mark under the name. Null for none.</summary>
    public required string? Code { get; init; }
}

[ApiController]
[Route("v1/workspace")]
[Tags("Workspace")]
public sealed class WorkspaceController(IConfiguration configuration) : ControllerBase
{
    /// <summary>The organisation this system belongs to</summary>
    /// <remarks>From the <c>Workspace</c> settings.</remarks>
    [HttpGet(Name = "getWorkspace")]
    public WorkspaceResponse Get() => new()
    {
        Name = configuration["Workspace:Name"] ?? "",
        Code = configuration["Workspace:Code"] is { Length: > 0 } code ? code : null,
    };
}

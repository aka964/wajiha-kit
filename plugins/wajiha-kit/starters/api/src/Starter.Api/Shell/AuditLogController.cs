using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Starter.Api.Http;
using Starter.Application.Auth;
using Starter.Application.Changes;
using Starter.Application.Common;
using Starter.Domain;
using Starter.Domain.Changes;

namespace Starter.Api.Shell;

public sealed record AuditLogQuery : PageQuery
{
    [Description("Only one kind of record, such as `SUPPLIER`.")]
    [FromQuery(Name = "entity"), StringLength(Change.RecordTypeMaxLength), RegularExpression(TypedText.OneLine)]
    public string? Entity { get; init; }

    [Description("Only one record.")]
    [FromQuery(Name = "entityId")]
    public Guid? EntityId { get; init; }
}

public sealed record FieldChangeResponse
{
    /// <summary>The field, named as in the record's own response.</summary>
    /// <example>phone</example>
    public required string Field { get; init; }

    /// <summary>Null when it had no value.</summary>
    public required JsonElement? OldValue { get; init; }

    public required JsonElement? NewValue { get; init; }
}

public sealed record AuditLogResponse
{
    public required Guid Id { get; init; }

    /// <example>SUPPLIER</example>
    public required string Entity { get; init; }

    public required Guid EntityId { get; init; }

    /// <summary><c>CREATE</c>, <c>UPDATE</c> or <c>DELETE</c>.</summary>
    /// <example>UPDATE</example>
    public required string Action { get; init; }

    /// <summary>The user, whose name <c>directory/resolve</c> gives. Null when the system did it.</summary>
    public required Guid? ChangedBy { get; init; }

    public required DateTimeOffset ChangedAt { get; init; }

    public required IReadOnlyList<FieldChangeResponse> Changes { get; init; }

    public static AuditLogResponse From(ChangeView view) => new()
    {
        Id = view.Id,
        Entity = view.RecordType,
        EntityId = view.RecordId,
        Action = view.Action.ToString().ToUpperInvariant(),
        ChangedBy = view.ChangedBy,
        ChangedAt = view.ChangedAt,
        Changes = [.. view.Fields.Select(field => new FieldChangeResponse
        {
            Field = field.Field, OldValue = field.OldValue, NewValue = field.NewValue,
        })],
    };
}

[ApiController]
[Route("v1/audit-log")]
[Tags("Audit log")]
public sealed class AuditLogController(IChangeQueries queries) : ControllerBase
{
    /// <summary>Who changed what</summary>
    /// <remarks>Newest first. A password only shows that it changed.</remarks>
    [HttpGet(Name = "listAuditLog")]
    [Authorize(Policy = Permissions.AuditLogRead)]
    public async Task<ActionResult<PageResult<AuditLogResponse>>> List(
        [FromQuery] AuditLogQuery query, CancellationToken cancellationToken)
    {
        var page = await queries.ListAsync(query.Entity, query.EntityId, query.ToPageRequest(), cancellationToken);
        return page.Map(AuditLogResponse.From);
    }
}

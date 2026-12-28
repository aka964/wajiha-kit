using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Starter.Api.Auth;
using Starter.Api.Http;
using Starter.Api.OpenApi;
using Starter.Application.Notifications;
using Starter.Domain;

namespace Starter.Api.Shell;

public sealed record NotificationListQuery : PageQuery;

public sealed record NotificationResponse
{
    public required Guid Id { get; init; }

    /// <summary><c>INFO</c>, <c>SUCCESS</c>, <c>WARNING</c> or <c>DANGER</c>.</summary>
    /// <example>INFO</example>
    public required string Type { get; init; }

    /// <summary>In the language of the request, like the message.</summary>
    /// <example>A supplier was stopped</example>
    public required string Title { get; init; }

    /// <example>Northwind Paper is no longer offered in new work.</example>
    public required string Message { get; init; }

    /// <summary>The record it is about.</summary>
    /// <example>SUPPLIER</example>
    public required string? EntityType { get; init; }

    public required Guid? EntityId { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required bool Read { get; init; }
}

public sealed record NotificationPageResponse
{
    /// <summary>Across every page.</summary>
    public required int UnreadCount { get; init; }

    public required IReadOnlyList<NotificationResponse> Items { get; init; }

    public required int Total { get; init; }

    public required int Page { get; init; }

    public required int PageSize { get; init; }
}

/// <summary>The caller's own notifications.</summary>
[ApiController]
[Route("v1/notifications")]
[Tags("Notifications")]
public sealed class NotificationsController(
    INotificationStore store, IStringLocalizer<Messages> messages, TimeProvider clock) : ControllerBase
{
    /// <summary>List my notifications</summary>
    /// <remarks>Newest first.</remarks>
    [HttpGet(Name = "listNotifications")]
    public async Task<NotificationPageResponse> List(
        [FromQuery] NotificationListQuery query, CancellationToken cancellationToken)
    {
        var page = await store.ListAsync(User.Id(), query.ToPageRequest(), cancellationToken);
        return new NotificationPageResponse
        {
            UnreadCount = await store.CountUnreadAsync(User.Id(), cancellationToken),
            Items = [.. page.Items.Select(ToResponse)],
            Total = page.Total,
            Page = page.Page,
            PageSize = page.PageSize,
        };
    }

    /// <summary>Mark one as read</summary>
    [HttpPost("{id:guid}/read", Name = "readNotification")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [FailsWith(404, ErrorCodes.NotificationNotFound)]
    public async Task<IActionResult> Read(Guid id, CancellationToken cancellationToken) =>
        await store.MarkReadAsync(User.Id(), id, clock.GetUtcNow(), cancellationToken)
            ? NoContent()
            : throw new DomainException(ErrorKind.NotFound, ErrorCodes.NotificationNotFound);

    private NotificationResponse ToResponse(NotificationView view) => new()
    {
        Id = view.Id,
        Type = view.Level.ToString().ToUpperInvariant(),
        Title = messages[$"NOTICE_{view.Kind}"],
        Message = messages[$"NOTICE_{view.Kind}_TEXT", [.. view.Arguments]],
        EntityType = view.RecordType,
        EntityId = view.RecordId,
        CreatedAt = view.CreatedAt,
        Read = view.IsRead,
    };
}

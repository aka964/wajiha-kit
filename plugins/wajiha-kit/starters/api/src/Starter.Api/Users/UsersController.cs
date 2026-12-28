using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Starter.Api.Auth;
using Starter.Api.Http;
using Starter.Api.OpenApi;
using Starter.Application.Auth;
using Starter.Application.Common;
using Starter.Application.Users;
using Starter.Domain;

namespace Starter.Api.Users;

/// <summary>Who can sign in, and what they may do. Part of every project: the first administrator adds the others here.</summary>
[ApiController]
[Route("v1/users")]
[Tags("Users")]
public sealed class UsersController(IUserQueries queries) : ControllerBase
{
    /// <summary>List users</summary>
    [HttpGet(Name = "listUsers")]
    [Authorize(Policy = Permissions.UserRead)]
    public async Task<ActionResult<PageResult<UserResponse>>> List(
        [FromQuery] UserListQuery query, CancellationToken cancellationToken)
    {
        var page = await queries.ListAsync(query.ToFilter(), query.ToPageRequest(), cancellationToken);
        return page.Map(UserResponse.From);
    }

    /// <summary>Get one user</summary>
    [HttpGet("{id:guid}", Name = "getUser")]
    [Authorize(Policy = Permissions.UserRead)]
    [HasEntityTag]
    [FailsWith(404, ErrorCodes.UserNotFound)]
    public Task<UserResponse> Get(Guid id, CancellationToken cancellationToken) => ReadAsync(id, cancellationToken);

    /// <summary>Add a user</summary>
    [HttpPost(Name = "createUser")]
    [Authorize(Policy = Permissions.UserCreate)]
    [ProducesResponseType<UserResponse>(StatusCodes.Status201Created)]
    [HasEntityTag]
    [FailsWith(409, ErrorCodes.UsernameTaken, "username")]
    public async Task<IActionResult> Create(
        CreateUserRequest request, [FromServices] CreateUser create, CancellationToken cancellationToken)
    {
        var id = await create.HandleAsync(
            User.Id(), request.Username, request.Name, request.Role, request.Password, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id }, await ReadAsync(id, cancellationToken));
    }

    /// <summary>Change a user's name and access</summary>
    /// <remarks>
    /// A new role or state ends the user's sessions. An access token they already hold works until it expires, within
    /// minutes. Nobody changes their own role or state.
    /// </remarks>
    [HttpPut("{id:guid}", Name = "updateUser")]
    [Authorize(Policy = Permissions.UserUpdate)]
    [AcceptsIfMatch]
    [HasEntityTag]
    [FailsWith(404, ErrorCodes.UserNotFound)]
    [FailsWith(409, ErrorCodes.CannotChangeOwnAccess)]
    [FailsWith(412, ErrorCodes.StaleVersion)]
    public async Task<UserResponse> Update(
        Guid id, UpdateUserRequest request, [FromServices] UpdateUser update, CancellationToken cancellationToken)
    {
        await update.HandleAsync(
            User.Id(), id, request.Name, request.Role, request.IsActive!.Value, Request.ExpectedVersion(), cancellationToken);
        return await ReadAsync(id, cancellationToken);
    }

    /// <summary>Give a user a new password</summary>
    /// <remarks>Ends every session of that user. Not for one's own: <c>changePassword</c> asks for the current one.</remarks>
    [HttpPost("{id:guid}/reset-password", Name = "resetUserPassword")]
    [Authorize(Policy = Permissions.UserUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [FailsWith(404, ErrorCodes.UserNotFound)]
    [FailsWith(409, ErrorCodes.CannotResetOwnPassword)]
    public async Task<IActionResult> ResetPassword(
        Guid id, ResetPasswordRequest request, [FromServices] ResetPassword reset, CancellationToken cancellationToken)
    {
        await reset.HandleAsync(User.Id(), id, request.NewPassword, cancellationToken);
        return NoContent();
    }

    private async Task<UserResponse> ReadAsync(Guid id, CancellationToken cancellationToken)
    {
        var view = await queries.GetAsync(id, cancellationToken);
        Response.SetEntityTag(view.Version);
        return UserResponse.From(view);
    }
}

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Starter.Api.Http;
using Starter.Api.OpenApi;
using Starter.Application.Auth;
using Starter.Domain;
using Starter.Infrastructure.Auth;

namespace Starter.Api.Auth;

[ApiController]
[Route("v1/auth")]
[Tags("Auth")]
public sealed class AuthController(IOptions<AuthOptions> options) : ControllerBase
{
    private const string RefreshCookie = "refresh_token";

    private bool UseCookie => options.Value.RefreshTokenInCookie;

    /// <summary>Sign in</summary>
    /// <remarks>
    /// An unknown user, a wrong password and a paused account get the same answer. Five wrong passwords in a row pause
    /// the account for five minutes.
    /// </remarks>
    [HttpPost("login", Name = "signIn")]
    [AllowAnonymous]
    [EnableRateLimiting(HttpSetup.GuessableLimit)]
    [FailsWith(401, ErrorCodes.InvalidCredentials)]
    [FailsWith(429, ErrorCodes.TooManyRequests)]
    public async Task<ActionResult<SessionResponse>> SignIn(
        SignInRequest request, [FromServices] SignIn signIn, CancellationToken cancellationToken)
    {
        var session = await signIn.HandleAsync(request.Username, request.Password, cancellationToken);
        KeepInCookie(session.RefreshToken);
        return SessionResponse.From(session, showRefreshToken: !UseCookie);
    }

    /// <summary>Get a new access token</summary>
    /// <remarks>
    /// Needs no access token. The refresh token works once and the answer carries the next one. Sending one that was
    /// already used ends the session.
    /// </remarks>
    // Not rate limited: the token is 256 random bits, and an office behind one address refreshes many sessions a minute.
    [HttpPost("refresh", Name = "refreshSession")]
    [AllowAnonymous]
    [FailsWith(401, ErrorCodes.InvalidRefreshToken)]
    public async Task<ActionResult<RefreshResponse>> Refresh(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RefreshTokenRequest? request,
        [FromServices] RefreshSession refreshSession,
        CancellationToken cancellationToken)
    {
        var session = await refreshSession.HandleAsync(SentToken(request), cancellationToken);
        KeepInCookie(session.RefreshToken);
        return new RefreshResponse
        {
            AccessToken = session.AccessToken,
            RefreshToken = UseCookie ? null : session.RefreshToken,
        };
    }

    /// <summary>Sign out</summary>
    /// <remarks>Ends the session of the refresh token. Signing out twice is fine.</remarks>
    [HttpPost("logout", Name = "signOut")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SignOut(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RefreshTokenRequest? request,
        [FromServices] SignOut signOut,
        CancellationToken cancellationToken)
    {
        await signOut.HandleAsync(SentToken(request), cancellationToken);
        if (UseCookie)
        {
            Response.Cookies.Delete(RefreshCookie, CookieOptions());
        }

        return NoContent();
    }

    /// <summary>Change the password</summary>
    /// <remarks>Ends every session of the user, this one included: sign in again with the new password.</remarks>
    [HttpPost("change-password", Name = "changePassword")]
    [EnableRateLimiting(HttpSetup.GuessableLimit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [FailsWith(400, ErrorCodes.WrongCurrentPassword, "currentPassword")]
    [FailsWith(429, ErrorCodes.TooManyRequests)]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordRequest request, [FromServices] ChangePassword changePassword, CancellationToken cancellationToken)
    {
        await changePassword.HandleAsync(User.Id(), request.CurrentPassword, request.NewPassword, cancellationToken);
        return NoContent();
    }

    /// <summary>The signed-in user</summary>
    [HttpGet("/v1/me", Name = "getMe")]
    public async Task<ActionResult<MeResponse>> Me(
        [FromServices] IUserRepository users, CancellationToken cancellationToken)
    {
        var user = await users.FindAsync(User.Id(), cancellationToken);
        return user is { IsActive: true }
            ? new MeResponse
            {
                UserId = user.Id,
                Username = user.Username,
                DisplayName = user.Name,
                Roles = [user.Role],
                Permissions = Roles.PermissionsOf(user.Role),
            }
            : throw new DomainException(ErrorKind.Unauthenticated, ErrorCodes.Unauthenticated);
    }

    /// <summary>Change my name</summary>
    /// <remarks>The name others see. The user name and the role are an administrator's to change.</remarks>
    [HttpPut("/v1/me", Name = "renameMe")]
    public async Task<ActionResult<MeResponse>> Rename(
        RenameSelfRequest request,
        [FromServices] RenameSelf rename,
        [FromServices] IUserRepository users,
        CancellationToken cancellationToken)
    {
        await rename.HandleAsync(User.Id(), request.DisplayName, cancellationToken);
        return await Me(users, cancellationToken);
    }

    private string? SentToken(RefreshTokenRequest? request) =>
        UseCookie ? Request.Cookies[RefreshCookie] : request?.RefreshToken;

    private void KeepInCookie(string refreshToken)
    {
        if (UseCookie)
        {
            var cookie = CookieOptions();
            cookie.MaxAge = TimeSpan.FromDays(options.Value.RefreshTokenDays);
            Response.Cookies.Append(RefreshCookie, refreshToken, cookie);
        }
    }

    /// <summary>
    /// Strict: another site cannot make the browser send it, which is what protects refresh and sign-out from forged
    /// requests. The frontend and the API must therefore share a site (app.example.com and api.example.com do).
    /// </summary>
    private static CookieOptions CookieOptions() => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/v1/auth",
    };
}

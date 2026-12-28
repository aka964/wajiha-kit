using System.Security.Claims;
using Starter.Application.Common;
using Starter.Infrastructure.Auth;

namespace Starter.Api.Auth;

internal static class CurrentUser
{
    /// <summary>The caller, from the verified token. Never from anything the request says.</summary>
    public static Guid Id(this ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue(TokenClaims.UserId)!);

    /// <summary>The kinds of record the caller may read.</summary>
    public static RecordType[] ReadableTypes(this ClaimsPrincipal user) =>
        [.. RecordTypes.All.Where(type => user.HasClaim(TokenClaims.Permissions, type.ReadPermission))];
}

internal sealed class HttpCaller(IHttpContextAccessor accessor) : ICaller
{
    public Guid? UserId => accessor.HttpContext?.User is { Identity.IsAuthenticated: true } user ? user.Id() : null;
}

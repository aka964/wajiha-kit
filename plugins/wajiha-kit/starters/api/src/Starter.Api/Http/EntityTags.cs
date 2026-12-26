using System.Globalization;
using Microsoft.Net.Http.Headers;
using Starter.Domain;

namespace Starter.Api.Http;

/// <summary>A record's version on the wire: <c>ETag</c> on the way out, <c>If-Match</c> on the way back.</summary>
public static class EntityTags
{
    public static void SetEntityTag(this HttpResponse response, uint version) =>
        response.Headers.ETag = $"\"{version.ToString(CultureInfo.InvariantCulture)}\"";

    /// <summary>
    /// The version the caller read, or null when it sent no <c>If-Match</c> (or <c>*</c>). A value this API never issued
    /// cannot be the current version, so it is refused like an old one.
    /// </summary>
    public static uint? ExpectedVersion(this HttpRequest request)
    {
        var sent = request.Headers.IfMatch.ToString();
        if (sent is "" or "*")
        {
            return null;
        }

        return EntityTagHeaderValue.TryParse(sent, out var tag)
            && !tag.IsWeak
            && uint.TryParse(tag.Tag.AsSpan().Trim('"'), NumberStyles.None, CultureInfo.InvariantCulture, out var version)
                ? version
                : throw new DomainException(ErrorKind.Stale, ErrorCodes.StaleVersion);
    }
}

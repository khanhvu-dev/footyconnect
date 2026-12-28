using System.Text.RegularExpressions;
using Asp.Versioning;
using Microsoft.AspNetCore.Http;

namespace FootyConnect.WebAPI.Versioning;

/// <summary>
/// Reads the API version from the <c>/api/v{version}/...</c> URL segment.
/// </summary>
/// <remarks>
/// The built-in URL segment reader reports an unsupported URL version as 404 because the routing
/// system cannot distinguish a missing route from an unsupported version. Reading the path segment
/// before the matcher policy runs keeps URL segments as the only version source while letting an
/// unsupported version reach the policy and return HTTP 400.
/// </remarks>
public sealed partial class ApiPathVersionReader : UrlSegmentApiVersionReader
{
    [GeneratedRegex(@"^/api/v(?<version>[^/]+)(?:/|$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex VersionSegmentRegex();

    public override IReadOnlyList<string> Read(HttpRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        Match match = VersionSegmentRegex().Match(request.Path.Value ?? string.Empty);

        return match.Success
            ? [Uri.UnescapeDataString(match.Groups["version"].Value)]
            : [];
    }
}

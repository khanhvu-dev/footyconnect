using FootyConnect.Application.Abstractions;
using System.Globalization;

namespace FootyConnect.Application.Discovery.GetDiscoveryFeed;

public static class DiscoveryCacheKey
{
    public static string Build(GetDiscoveryFeedQuery query, int page, int pageSize)
    {
        string nameKey = string.IsNullOrEmpty(query.Name)
            ? "-"
            : $"={Uri.EscapeDataString(query.Name)}";

        return string.Join(
            "|",
            DiscoveryCacheKeys.Feed,
            query.CallerUserId.ToString("N"),
            query.TeamId?.ToString("N") ?? "-",
            nameKey,
            query.SkillLevel?.ToString() ?? "-",
            query.MatchFormat?.ToString() ?? "-",
            query.BusyFromUtc?.ToString("O", CultureInfo.InvariantCulture) ?? "-",
            query.BusyToUtc?.ToString("O", CultureInfo.InvariantCulture) ?? "-",
            page.ToString(CultureInfo.InvariantCulture),
            pageSize.ToString(CultureInfo.InvariantCulture));
    }
}

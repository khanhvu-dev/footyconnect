using FootyConnect.Application.Abstractions;

namespace FootyConnect.Application.Discovery.GetDiscoveryFeed;

internal static class DiscoveryPaging
{
    public static (int Page, int PageSize) Resolve(
        GetDiscoveryFeedQuery query,
        IDiscoveryFeedSettings settings)
    {
        int page = Math.Max(1, query.Page ?? 1);
        int maxPageSize = Math.Max(1, settings.MaxPageSize);
        int pageSize = query.PageSize ?? settings.DefaultPageSize;
        pageSize = Math.Clamp(pageSize, 1, maxPageSize);

        return (page, pageSize);
    }
}

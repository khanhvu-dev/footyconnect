namespace FootyConnect.Application.MatchRequests.List;

internal static class MatchRequestPaging
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 50;

    public static (int Page, int PageSize) Resolve(GetMatchRequestsQuery query)
    {
        int page = Math.Max(1, query.Page ?? 1);
        int pageSize = Math.Clamp(query.PageSize ?? DefaultPageSize, 1, MaxPageSize);
        return (page, pageSize);
    }
}

using System.Globalization;
using FootyConnect.Application.Discovery.GetDiscoveryFeed;
using FootyConnect.Application.MatchRequests.List;
using FootyConnect.Domain.Enums;

namespace FootyConnect.Application.Common.Links;

public sealed class ResourceLinkBuilder : IResourceLinkBuilder
{
    private const string ApiBase = "/api/v2";
    private const string GetMethod = "GET";
    private const string PostMethod = "POST";

    public IReadOnlyDictionary<string, LinkDto> BuildDiscoveryTeamLinks(Guid teamId)
    {
        return new Dictionary<string, LinkDto>
        {
            [LinkRelations.Team] = Link($"{ApiBase}/teams/{teamId}", GetMethod)
        };
    }

    public IReadOnlyDictionary<string, LinkDto> BuildDiscoveryCollectionLinks(
        GetDiscoveryFeedQuery query,
        int page,
        int pageSize,
        int total)
    {
        var links = new Dictionary<string, LinkDto>
        {
            [LinkRelations.Self] = Link(BuildDiscoveryPath(query, page, pageSize), GetMethod)
        };

        int totalPages = total <= 0 ? 1 : (int)Math.Ceiling(total / (double)pageSize);
        if (page < totalPages)
        {
            links[LinkRelations.Next] = Link(BuildDiscoveryPath(query, page + 1, pageSize), GetMethod);
        }

        if (page > 1 && page <= totalPages)
        {
            links[LinkRelations.Prev] = Link(BuildDiscoveryPath(query, page - 1, pageSize), GetMethod);
        }

        return links;
    }

    public IReadOnlyDictionary<string, LinkDto> BuildMatchRequestCollectionLinks(
        GetMatchRequestsQuery query,
        int page,
        int pageSize,
        int total)
    {
        var links = new Dictionary<string, LinkDto>
        {
            [LinkRelations.Self] = Link(BuildMatchRequestPath(query, page, pageSize), GetMethod)
        };

        int totalPages = total <= 0 ? 1 : (int)Math.Ceiling(total / (double)pageSize);
        if (page < totalPages)
        {
            links[LinkRelations.Next] = Link(BuildMatchRequestPath(query, page + 1, pageSize), GetMethod);
        }

        if (page > 1 && page <= totalPages)
        {
            links[LinkRelations.Prev] = Link(BuildMatchRequestPath(query, page - 1, pageSize), GetMethod);
        }

        return links;
    }

    public IReadOnlyDictionary<string, LinkDto> BuildMatchRequestLinks(MatchRequestLinkContext context)
    {
        string requestPath = $"{ApiBase}/match-requests/{context.RequestId}";
        var links = new Dictionary<string, LinkDto>
        {
            [LinkRelations.Self] = Link(requestPath, GetMethod),
            [LinkRelations.RequestingTeam] = Link($"{ApiBase}/teams/{context.RequestingTeamId}", GetMethod),
            [LinkRelations.OpponentTeam] = Link($"{ApiBase}/teams/{context.OpponentTeamId}", GetMethod)
        };

        bool isPending = context.Status == MatchRequestStatus.Pending;
        bool isExpired = context.NowUtc >= context.ExpiresAtUtc;

        if (isPending && !isExpired && context.CurrentUserId == context.OpponentTeamManagerId)
        {
            links[LinkRelations.Accept] = Link($"{requestPath}/accept", PostMethod);
            links[LinkRelations.Decline] = Link($"{requestPath}/decline", PostMethod);
        }

        if (isPending && !isExpired && context.CurrentUserId == context.RequestingTeamManagerId)
        {
            links[LinkRelations.Cancel] = Link($"{requestPath}/cancel", PostMethod);
        }

        if (context.Status == MatchRequestStatus.Accepted && context.MatchId.HasValue)
        {
            links[LinkRelations.Match] = Link($"{ApiBase}/matches/{context.MatchId.Value}", GetMethod);
        }

        return links;
    }

    public IReadOnlyDictionary<string, LinkDto> BuildMatchLinks(MatchLinkContext context)
    {
        string matchPath = $"{ApiBase}/matches/{context.MatchId}";
        var links = new Dictionary<string, LinkDto>
        {
            [LinkRelations.Self] = Link(matchPath, GetMethod),
            [LinkRelations.TeamA] = Link($"{ApiBase}/teams/{context.TeamAId}", GetMethod),
            [LinkRelations.TeamB] = Link($"{ApiBase}/teams/{context.TeamBId}", GetMethod),
            [LinkRelations.Request] = Link($"{ApiBase}/match-requests/{context.MatchRequestId}", GetMethod)
        };

        bool canCancel = context.Status is MatchStatus.Scheduled or MatchStatus.Confirmed
            && (context.CurrentUserId == context.TeamAManagerId
                || context.CurrentUserId == context.TeamBManagerId);

        if (canCancel)
        {
            links[LinkRelations.Cancel] = Link($"{matchPath}/cancel", PostMethod);
        }

        return links;
    }

    private static LinkDto Link(string href, string method) => new(href, method);

    private static string BuildDiscoveryPath(GetDiscoveryFeedQuery query, int page, int pageSize)
    {
        var parameters = new List<string>();

        AddParameter(parameters, "name", query.Name);
        AddParameter(parameters, "skillLevel", query.SkillLevel?.ToString());
        AddParameter(parameters, "matchFormat", query.MatchFormat?.ToString());
        AddParameter(
            parameters,
            "busyFromUtc",
            query.BusyFromUtc?.ToString("O", CultureInfo.InvariantCulture));
        AddParameter(
            parameters,
            "busyToUtc",
            query.BusyToUtc?.ToString("O", CultureInfo.InvariantCulture));
        AddParameter(parameters, "teamId", query.TeamId?.ToString());
        AddParameter(parameters, "page", page.ToString(CultureInfo.InvariantCulture));
        AddParameter(parameters, "pageSize", pageSize.ToString(CultureInfo.InvariantCulture));

        return $"{ApiBase}/discovery/teams?{string.Join("&", parameters)}";
    }

    private static string BuildMatchRequestPath(GetMatchRequestsQuery query, int page, int pageSize)
    {
        var parameters = new List<string>();

        AddParameter(parameters, "direction", query.Direction?.ToString());
        AddParameter(parameters, "status", query.Status?.ToString());
        AddParameter(parameters, "page", page.ToString(CultureInfo.InvariantCulture));
        AddParameter(parameters, "pageSize", pageSize.ToString(CultureInfo.InvariantCulture));

        return $"{ApiBase}/match-requests?{string.Join("&", parameters)}";
    }

    private static void AddParameter(List<string> parameters, string name, string? value)
    {
        if (value is not null)
        {
            parameters.Add($"{name}={Uri.EscapeDataString(value)}");
        }
    }
}

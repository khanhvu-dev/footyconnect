using FootyConnect.Application.Discovery.GetDiscoveryFeed;
using FootyConnect.Application.MatchRequests.List;

namespace FootyConnect.Application.Common.Links;

public interface IResourceLinkBuilder
{
    IReadOnlyDictionary<string, LinkDto> BuildDiscoveryTeamLinks(Guid teamId);

    IReadOnlyDictionary<string, LinkDto> BuildDiscoveryCollectionLinks(
        GetDiscoveryFeedQuery query,
        int page,
        int pageSize,
        int total);

    IReadOnlyDictionary<string, LinkDto> BuildMatchRequestCollectionLinks(
        GetMatchRequestsQuery query,
        int page,
        int pageSize,
        int total);

    IReadOnlyDictionary<string, LinkDto> BuildMatchRequestLinks(MatchRequestLinkContext context);

    IReadOnlyDictionary<string, LinkDto> BuildMatchLinks(MatchLinkContext context);
}

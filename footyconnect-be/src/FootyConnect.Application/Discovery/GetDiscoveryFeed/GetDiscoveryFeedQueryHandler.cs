using FootyConnect.Application.Abstractions;
using FootyConnect.Application.Abstractions.Queries;
using FootyConnect.Application.Common;
using FootyConnect.Application.Common.Results;
using FootyConnect.Application.Discovery.DTOs;
using FootyConnect.Domain.Repositories;

namespace FootyConnect.Application.Discovery.GetDiscoveryFeed;

public class GetDiscoveryFeedQueryHandler(
    IDiscoveryRepository discoveryRepository,
    IDiscoveryFeedSettings settings)
    : IQueryHandler<GetDiscoveryFeedQuery, PagedResult<DiscoveryTeamDto>>
{
    public async Task<Result<PagedResult<DiscoveryTeamDto>>> HandleAsync(
        GetDiscoveryFeedQuery query,
        CancellationToken cancellationToken)
    {
        (int page, int pageSize) = DiscoveryPaging.Resolve(query, settings);

        var filter = new DiscoveryFilter(
            query.CallerUserId,
            query.TeamId,
            query.Name,
            query.SkillLevel,
            query.MatchFormat,
            query.BusyFromUtc,
            query.BusyToUtc,
            page,
            pageSize);

        DiscoveryPage result = await discoveryRepository.GetTeamsAsync(filter, cancellationToken);

        var pagedResult = new PagedResult<DiscoveryTeamDto>(
            result.Items.ToDtos(),
            result.Total,
            page,
            pageSize);

        return Result.Success(pagedResult);
    }
}

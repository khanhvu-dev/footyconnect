using FootyConnect.Application.Abstractions;
using FootyConnect.Application.Abstractions.Queries;
using FootyConnect.Application.Common;
using FootyConnect.Application.Common.Results;
using FootyConnect.Application.Discovery.DTOs;
using Microsoft.Extensions.DependencyInjection;

namespace FootyConnect.Application.Discovery.GetDiscoveryFeed;

public class CachedDiscoveryFeedQueryHandler(
    IQueryHandler<GetDiscoveryFeedQuery, PagedResult<DiscoveryTeamDto>> innerHandler,
    [FromKeyedServices(DiscoveryCacheKeys.Feed)] IDiscoveryCache discoveryCache,
    IDiscoveryFeedSettings settings)
    : IQueryHandler<GetDiscoveryFeedQuery, PagedResult<DiscoveryTeamDto>>
{
    public async Task<Result<PagedResult<DiscoveryTeamDto>>> HandleAsync(
        GetDiscoveryFeedQuery query,
        CancellationToken cancellationToken)
    {
        (int page, int pageSize) = DiscoveryPaging.Resolve(query, settings);
        string cacheKey = DiscoveryCacheKey.Build(query, page, pageSize);

        PagedResult<DiscoveryTeamDto>? cached = await discoveryCache.GetAsync(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return Result.Success(cached);
        }

        Result<PagedResult<DiscoveryTeamDto>> result = await innerHandler.HandleAsync(query, cancellationToken);
        if (result.IsFailure)
        {
            return result;
        }

        await discoveryCache.SetAsync(cacheKey, result.Value, cancellationToken);

        return result;
    }
}

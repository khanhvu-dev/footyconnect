using FootyConnect.Application.Abstractions;
using FootyConnect.Application.Abstractions.Queries;
using FootyConnect.Application.Common;
using FootyConnect.Application.Common.Links;
using FootyConnect.Application.Common.Results;
using FootyConnect.Application.Discovery.DTOs;
using Microsoft.Extensions.DependencyInjection;

namespace FootyConnect.Application.Discovery.GetDiscoveryFeed;

public class CachedDiscoveryFeedQueryHandler(
    IQueryHandler<GetDiscoveryFeedQuery, PagedResult<DiscoveryTeamDto>> innerHandler,
    [FromKeyedServices(DiscoveryCacheKeys.Feed)] IDiscoveryCache discoveryCache,
    IDiscoveryFeedSettings settings,
    IResourceLinkBuilder linkBuilder)
    : IQueryHandler<GetDiscoveryFeedQuery, PagedResult<DiscoveryTeamDto>>
{
    public async Task<Result<PagedResult<DiscoveryTeamDto>>> HandleAsync(
        GetDiscoveryFeedQuery query,
        CancellationToken cancellationToken)
    {
        (int page, int pageSize) = DiscoveryPaging.Resolve(query, settings);
        string cacheKey = DiscoveryCacheKey.Build(query, page, pageSize);

        PagedResult<DiscoveryTeamDto>? pageResult =
            await discoveryCache.GetAsync(cacheKey, cancellationToken);

        if (pageResult is null)
        {
            Result<PagedResult<DiscoveryTeamDto>> result =
                await innerHandler.HandleAsync(query, cancellationToken);
            if (result.IsFailure)
            {
                return result;
            }

            pageResult = result.Value;
            await discoveryCache.SetAsync(cacheKey, pageResult, cancellationToken);
        }

        return Result.Success(BuildLinkedResult(query, pageResult));
    }

    private PagedResult<DiscoveryTeamDto> BuildLinkedResult(
        GetDiscoveryFeedQuery query,
        PagedResult<DiscoveryTeamDto> pageResult)
    {
        List<DiscoveryTeamDto> items = pageResult.Items
            .Select(item => item.WithLinks(linkBuilder.BuildDiscoveryTeamLinks(item.Id)))
            .ToList();

        IReadOnlyDictionary<string, LinkDto> links = linkBuilder.BuildDiscoveryCollectionLinks(
            query,
            pageResult.Page,
            pageResult.PageSize,
            pageResult.Total);

        return new PagedResult<DiscoveryTeamDto>(
            items,
            pageResult.Total,
            pageResult.Page,
            pageResult.PageSize)
        {
            Links = links
        };
    }
}

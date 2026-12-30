using FootyConnect.Application;
using FootyConnect.Application.Abstractions;
using FootyConnect.Application.Abstractions.Queries;
using FootyConnect.Application.Common;
using FootyConnect.Application.Common.Links;
using FootyConnect.Application.Common.Results;
using FootyConnect.Application.Discovery.DTOs;
using FootyConnect.Application.Discovery.GetDiscoveryFeed;
using FootyConnect.Domain.Enums;
using FootyConnect.Domain.Repositories;
using FootyConnect.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace FootyConnect.UnitTests;

public sealed class DiscoveryQueryTests
{
    private static readonly DiscoveryFeedSettings Settings = new();

    [Fact]
    public void Validator_RequiresBusyBoundsTogetherAndInOrder()
    {
        var validator = new GetDiscoveryFeedQueryValidator(Settings);

        Assert.True(validator.Validate(CreateQuery()).IsValid);
        Assert.False(validator.Validate(CreateQuery() with { BusyFromUtc = UtcNow }).IsValid);
        Assert.False(validator.Validate(CreateQuery() with { BusyToUtc = UtcNow }).IsValid);
        Assert.False(validator.Validate(CreateQuery() with
        {
            BusyFromUtc = UtcNow,
            BusyToUtc = UtcNow
        }).IsValid);
        Assert.False(validator.Validate(CreateQuery() with
        {
            BusyFromUtc = UtcNow,
            BusyToUtc = UtcNow.AddMinutes(-1)
        }).IsValid);
        Assert.True(validator.Validate(CreateQuery() with
        {
            BusyFromUtc = UtcNow,
            BusyToUtc = UtcNow.AddMinutes(1)
        }).IsValid);
    }

    [Fact]
    public void Validator_RejectsInvalidPagingAndAllowsMaximumPageSize()
    {
        var validator = new GetDiscoveryFeedQueryValidator(Settings);

        Assert.True(validator.Validate(CreateQuery() with { Page = null, PageSize = null }).IsValid);
        Assert.True(validator.Validate(CreateQuery() with { Page = 1, PageSize = Settings.MaxPageSize }).IsValid);
        Assert.False(validator.Validate(CreateQuery() with { Page = 0 }).IsValid);
        Assert.False(validator.Validate(CreateQuery() with { PageSize = 0 }).IsValid);
        Assert.False(validator.Validate(CreateQuery() with { PageSize = Settings.MaxPageSize + 1 }).IsValid);
    }

    [Fact]
    public async Task Handler_UsesDefaultPageSizeAndMapsRows()
    {
        Guid teamId = Guid.NewGuid();
        var repository = new RecordingDiscoveryRepository(teamId);
        var handler = new GetDiscoveryFeedQueryHandler(repository, Settings);

        Result<PagedResult<DiscoveryTeamDto>> result = await handler.HandleAsync(
            CreateQuery() with { Page = null, PageSize = null },
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(repository.Filter);
        Assert.Equal(1, repository.Filter.Page);
        Assert.Equal(Settings.DefaultPageSize, repository.Filter.PageSize);
        Assert.Equal(1, result.Value.Total);
        Assert.Equal(1, result.Value.Page);
        Assert.Equal(Settings.DefaultPageSize, result.Value.PageSize);
        DiscoveryTeamDto dto = Assert.Single(result.Value.Items);
        Assert.Equal(teamId, dto.Id);
        Assert.Equal("Alpha FC", dto.Name);
        Assert.True(dto.IsBusy);
    }

    [Fact]
    public async Task CachedDecorator_CachesPageRowsByKeyAndSkipsFailures()
    {
        var inner = new RecordingQueryHandler();
        var cache = new InMemoryDiscoveryCache();
        var handler = new CachedDiscoveryFeedQueryHandler(
            inner,
            cache,
            Settings,
            new ResourceLinkBuilder());
        var query = CreateQuery();

        Result<PagedResult<DiscoveryTeamDto>> first = await handler.HandleAsync(query, CancellationToken.None);
        Result<PagedResult<DiscoveryTeamDto>> second = await handler.HandleAsync(query, CancellationToken.None);

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.Equal(1, inner.CallCount);
        Assert.Equal(1, cache.SetCount);
        Assert.NotSame(first.Value, second.Value);
        Assert.Equal(first.Value.Total, second.Value.Total);
        Assert.Contains(LinkRelations.Self, first.Value.Links.Keys);
        Assert.Contains(LinkRelations.Self, second.Value.Links.Keys);

        await handler.HandleAsync(query with { Page = 2 }, CancellationToken.None);
        Assert.Equal(2, inner.CallCount);

        inner.ShouldFail = true;
        await handler.HandleAsync(query with { Page = 3 }, CancellationToken.None);
        await handler.HandleAsync(query with { Page = 3 }, CancellationToken.None);
        Assert.Equal(4, inner.CallCount);
    }

    [Fact]
    public async Task KeyedCacheResolution_ResolvesDecoratedHandlerAndInvalidator()
    {
        var services = new ServiceCollection();
        services.AddMemoryCache();
        services.AddInfrastructure();
        services.AddSingleton<IDiscoveryRepository>(new RecordingDiscoveryRepository(Guid.NewGuid()));
        services.AddHandlers();
        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        var handler = scope.ServiceProvider
            .GetRequiredService<IQueryHandler<GetDiscoveryFeedQuery, PagedResult<DiscoveryTeamDto>>>();

        Assert.IsType<CachedDiscoveryFeedQueryHandler>(handler);

        IDiscoveryCache cache = provider.GetRequiredKeyedService<IDiscoveryCache>(DiscoveryCacheKeys.Feed);
        IDiscoveryCacheInvalidator invalidator = provider.GetRequiredService<IDiscoveryCacheInvalidator>();
        Assert.NotNull(cache);
        Assert.NotNull(invalidator);
        Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<IDiscoveryCache>());

        var cached = new PagedResult<DiscoveryTeamDto>([], 0, 1, 20);
        await cache.SetAsync("discovery|test", cached);
        Assert.NotNull(await cache.GetAsync("discovery|test"));

        invalidator.Invalidate();
        Assert.Null(await cache.GetAsync("discovery|test"));
    }

    private static GetDiscoveryFeedQuery CreateQuery()
    {
        return new GetDiscoveryFeedQuery(Guid.NewGuid());
    }

    private static DateTime UtcNow => new(2026, 12, 28, 20, 0, 0, DateTimeKind.Utc);

    private sealed class DiscoveryFeedSettings : IDiscoveryFeedSettings
    {
        public int DefaultPageSize => 20;

        public int MaxPageSize => 50;
    }

    private sealed class RecordingDiscoveryRepository(Guid teamId) : IDiscoveryRepository
    {
        public DiscoveryFilter? Filter { get; private set; }

        public Task<DiscoveryPage> GetTeamsAsync(
            DiscoveryFilter filter,
            CancellationToken cancellationToken = default)
        {
            Filter = filter;
            var row = new DiscoveryTeamRow(
                teamId,
                "Alpha FC",
                "Manager A",
                MatchFormat.FiveASide,
                SkillLevel.Intermediate,
                2,
                true);
            return Task.FromResult(new DiscoveryPage([row], 1));
        }
    }

    private sealed class RecordingQueryHandler : IQueryHandler<GetDiscoveryFeedQuery, PagedResult<DiscoveryTeamDto>>
    {
        public int CallCount { get; private set; }

        public bool ShouldFail { get; set; }

        public Task<Result<PagedResult<DiscoveryTeamDto>>> HandleAsync(
            GetDiscoveryFeedQuery query,
            CancellationToken cancellationToken)
        {
            CallCount++;
            if (ShouldFail)
            {
                return Task.FromResult(Result.Failure<PagedResult<DiscoveryTeamDto>>(
                    new Error(ErrorType.ValidationError, "Invalid.")));
            }

            var page = new PagedResult<DiscoveryTeamDto>([], 0, query.Page ?? 1, query.PageSize ?? 20);
            return Task.FromResult(Result.Success(page));
        }
    }

    private sealed class InMemoryDiscoveryCache : IDiscoveryCache
    {
        private readonly Dictionary<string, PagedResult<DiscoveryTeamDto>> _entries = [];

        public int SetCount { get; private set; }

        public Task<PagedResult<DiscoveryTeamDto>?> GetAsync(
            string key,
            CancellationToken cancellationToken = default)
        {
            _entries.TryGetValue(key, out PagedResult<DiscoveryTeamDto>? value);
            return Task.FromResult(value);
        }

        public Task SetAsync(
            string key,
            PagedResult<DiscoveryTeamDto> value,
            CancellationToken cancellationToken = default)
        {
            SetCount++;
            _entries[key] = value;
            return Task.CompletedTask;
        }
    }
}

using FootyConnect.Application.Abstractions;
using FootyConnect.Application.Discovery.GetDiscoveryFeed;
using FootyConnect.Domain.Enums;

namespace FootyConnect.UnitTests;

public sealed class DiscoveryCacheKeyTests
{
    private static readonly Guid CallerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid TeamId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly DateTime BusyFromUtc = new(2026, 12, 28, 18, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime BusyToUtc = new(2026, 12, 28, 20, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Build_IsDeterministicAndNamespacedByDiscovery()
    {
        var query = CreateQuery();

        string first = DiscoveryCacheKey.Build(query, 2, 20);
        string second = DiscoveryCacheKey.Build(query, 2, 20);

        Assert.Equal(first, second);
        Assert.StartsWith($"{DiscoveryCacheKeys.Feed}|", first);
        Assert.Contains(CallerId.ToString("N"), first);
        Assert.Contains(TeamId.ToString("N"), first);
    }

    [Fact]
    public void Build_ChangesWithCallerFiltersAndPaging()
    {
        var query = CreateQuery();
        string key = DiscoveryCacheKey.Build(query, 1, 20);

        Assert.NotEqual(key, DiscoveryCacheKey.Build(query with { CallerUserId = Guid.NewGuid() }, 1, 20));
        Assert.NotEqual(key, DiscoveryCacheKey.Build(query with { TeamId = null }, 1, 20));
        Assert.NotEqual(key, DiscoveryCacheKey.Build(query with { Name = "Other" }, 1, 20));
        Assert.NotEqual(key, DiscoveryCacheKey.Build(query with { SkillLevel = SkillLevel.Advanced }, 1, 20));
        Assert.NotEqual(key, DiscoveryCacheKey.Build(query with { MatchFormat = MatchFormat.SevenASide }, 1, 20));
        Assert.NotEqual(key, DiscoveryCacheKey.Build(query with { BusyFromUtc = BusyFromUtc.AddMinutes(1) }, 1, 20));
        Assert.NotEqual(key, DiscoveryCacheKey.Build(query with { BusyToUtc = BusyToUtc.AddMinutes(1) }, 1, 20));
        Assert.NotEqual(key, DiscoveryCacheKey.Build(query, 2, 20));
        Assert.NotEqual(key, DiscoveryCacheKey.Build(query, 1, 50));
    }

    [Fact]
    public void Build_EscapesNameDelimitersAndUsesInvariantUtcFormatting()
    {
        var query = CreateQuery() with { Name = "Alpha | Beta" };

        string key = DiscoveryCacheKey.Build(query, 1, 20);

        Assert.Contains("=Alpha%20%7C%20Beta", key);
        Assert.Contains("2026-12-28T18:00:00.0000000Z", key);
        Assert.DoesNotContain("Alpha | Beta", key);
        Assert.NotEqual(
            DiscoveryCacheKey.Build(query with { Name = null }, 1, 20),
            DiscoveryCacheKey.Build(query with { Name = "-" }, 1, 20));
    }

    private static GetDiscoveryFeedQuery CreateQuery()
    {
        return new GetDiscoveryFeedQuery(
            CallerId,
            Name: "Alpha",
            SkillLevel: SkillLevel.Intermediate,
            MatchFormat: MatchFormat.FiveASide,
            BusyFromUtc: BusyFromUtc,
            BusyToUtc: BusyToUtc,
            Page: 1,
            PageSize: 20,
            TeamId: TeamId);
    }
}

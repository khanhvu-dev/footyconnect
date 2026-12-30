using System.Text.Json;
using FootyConnect.Application.Common.Links;
using FootyConnect.Application.Discovery.DTOs;
using FootyConnect.Application.Discovery.GetDiscoveryFeed;
using FootyConnect.Application.MatchRequests.List;
using FootyConnect.Domain.Enums;

namespace FootyConnect.UnitTests;

public sealed class ResourceLinkBuilderTests
{
    private static readonly Guid RequestId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid MatchId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid TeamAId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid TeamBId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid ManagerAId = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly Guid ManagerBId = Guid.Parse("66666666-6666-6666-6666-666666666666");
    private static readonly Guid OtherUserId = Guid.Parse("77777777-7777-7777-7777-777777777777");
    private static readonly DateTime NowUtc = new(2026, 12, 28, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FutureExpiryUtc = NowUtc.AddDays(1);

    private readonly ResourceLinkBuilder _builder = new();

    [Fact]
    public void DiscoveryTeamLinks_ContainOnlyRelativeTeamLink()
    {
        IReadOnlyDictionary<string, LinkDto> links = _builder.BuildDiscoveryTeamLinks(TeamAId);

        LinkDto team = Assert.Single(links).Value;
        Assert.Equal([LinkRelations.Team], links.Keys);
        Assert.Equal($"/api/v2/teams/{TeamAId}", team.Href);
        Assert.Equal("GET", team.Method);
        AssertRelative(links);
    }

    [Fact]
    public void DiscoveryCollectionLinks_IncludeSelfAndPagingWhenPresent()
    {
        var query = new GetDiscoveryFeedQuery(
            ManagerAId,
            Name: "Alpha & Co",
            SkillLevel: SkillLevel.Intermediate,
            MatchFormat: MatchFormat.FiveASide,
            BusyFromUtc: NowUtc,
            BusyToUtc: NowUtc.AddHours(1),
            Page: 2,
            PageSize: 20,
            TeamId: TeamAId);

        IReadOnlyDictionary<string, LinkDto> links =
            _builder.BuildDiscoveryCollectionLinks(query, page: 2, pageSize: 20, total: 55);

        Assert.Equal(
            [LinkRelations.Next, LinkRelations.Prev, LinkRelations.Self],
            links.Keys.OrderBy(key => key, StringComparer.Ordinal));
        Assert.Contains(LinkRelations.Self, links.Keys);
        Assert.Contains(LinkRelations.Next, links.Keys);
        Assert.Contains(LinkRelations.Prev, links.Keys);
        Assert.Contains("name=Alpha%20%26%20Co", links[LinkRelations.Self].Href);
        Assert.Contains($"teamId={TeamAId}", links[LinkRelations.Self].Href);
        Assert.Contains("page=2", links[LinkRelations.Self].Href);
        Assert.Contains("page=3", links[LinkRelations.Next].Href);
        Assert.Contains("page=1", links[LinkRelations.Prev].Href);
        Assert.Equal("GET", links[LinkRelations.Self].Method);
        AssertRelative(links);
    }

    [Fact]
    public void DiscoveryCollectionLinks_OmitNextOnLastPageAndOmitPrevOnFirstPage()
    {
        var query = new GetDiscoveryFeedQuery(ManagerAId);

        IReadOnlyDictionary<string, LinkDto> firstPage =
            _builder.BuildDiscoveryCollectionLinks(query, page: 1, pageSize: 20, total: 21);
        Assert.Contains(LinkRelations.Self, firstPage.Keys);
        Assert.Contains(LinkRelations.Next, firstPage.Keys);
        Assert.DoesNotContain(LinkRelations.Prev, firstPage.Keys);

        IReadOnlyDictionary<string, LinkDto> lastPage =
            _builder.BuildDiscoveryCollectionLinks(query, page: 2, pageSize: 20, total: 21);
        Assert.Contains(LinkRelations.Self, lastPage.Keys);
        Assert.DoesNotContain(LinkRelations.Next, lastPage.Keys);
        Assert.Contains(LinkRelations.Prev, lastPage.Keys);

        IReadOnlyDictionary<string, LinkDto> emptyPage =
            _builder.BuildDiscoveryCollectionLinks(query, page: 1, pageSize: 20, total: 0);
        Assert.Equal([LinkRelations.Self], emptyPage.Keys);
        Assert.Contains("page=1&pageSize=20", emptyPage[LinkRelations.Self].Href);
    }

    [Fact]
    public void MatchRequestCollectionLinks_IncludeSelfAndPagingWithFilters()
    {
        var query = new GetMatchRequestsQuery(
            ManagerAId,
            MatchRequestDirection.Incoming,
            MatchRequestStatus.Pending,
            Page: 2,
            PageSize: 1);

        IReadOnlyDictionary<string, LinkDto> links =
            _builder.BuildMatchRequestCollectionLinks(query, page: 2, pageSize: 1, total: 3);

        Assert.Equal(
            [LinkRelations.Next, LinkRelations.Prev, LinkRelations.Self],
            links.Keys.OrderBy(key => key, StringComparer.Ordinal));
        Assert.Contains("direction=Incoming", links[LinkRelations.Self].Href);
        Assert.Contains("status=Pending", links[LinkRelations.Self].Href);
        Assert.Contains("page=2&pageSize=1", links[LinkRelations.Self].Href);
        Assert.Contains("page=3", links[LinkRelations.Next].Href);
        Assert.Contains("page=1", links[LinkRelations.Prev].Href);
        Assert.StartsWith("/api/v2/match-requests?", links[LinkRelations.Self].Href);
        Assert.Equal("GET", links[LinkRelations.Self].Method);
        AssertRelative(links);
    }

    [Fact]
    public void MatchRequestCollectionLinks_OmitPagingOnSingleEmptyPage()
    {
        var query = new GetMatchRequestsQuery(ManagerAId);

        IReadOnlyDictionary<string, LinkDto> links =
            _builder.BuildMatchRequestCollectionLinks(query, page: 1, pageSize: 20, total: 0);

        Assert.Equal([LinkRelations.Self], links.Keys);
        Assert.Equal("/api/v2/match-requests?page=1&pageSize=20", links[LinkRelations.Self].Href);
    }

    [Fact]
    public void MatchRequestLinks_AllowDecisionLinksOnlyForOpponentManagerWhenPendingAndNotExpired()
    {
        MatchRequestLinkContext context = NewRequestContext(
            MatchRequestStatus.Pending,
            FutureExpiryUtc,
            currentUserId: ManagerBId);

        IReadOnlyDictionary<string, LinkDto> links = _builder.BuildMatchRequestLinks(context);

        Assert.Equal(
            [
                LinkRelations.Accept,
                LinkRelations.Decline,
                LinkRelations.OpponentTeam,
                LinkRelations.RequestingTeam,
                LinkRelations.Self
            ],
            links.Keys.OrderBy(key => key, StringComparer.Ordinal));
        Assert.DoesNotContain(LinkRelations.Cancel, links.Keys);
        Assert.DoesNotContain(LinkRelations.Match, links.Keys);
        Assert.Equal($"/api/v2/match-requests/{RequestId}/accept", links[LinkRelations.Accept].Href);
        Assert.Equal("POST", links[LinkRelations.Accept].Method);
        Assert.Equal($"/api/v2/match-requests/{RequestId}/decline", links[LinkRelations.Decline].Href);
        Assert.Equal("POST", links[LinkRelations.Decline].Method);
        Assert.Equal($"/api/v2/match-requests/{RequestId}", links[LinkRelations.Self].Href);
        Assert.Equal($"/api/v2/teams/{TeamAId}", links[LinkRelations.RequestingTeam].Href);
        Assert.Equal($"/api/v2/teams/{TeamBId}", links[LinkRelations.OpponentTeam].Href);
        AssertRelative(links);
    }

    [Fact]
    public void MatchRequestLinks_AllowCancelOnlyForRequestingManagerWhenPendingAndNotExpired()
    {
        MatchRequestLinkContext context = NewRequestContext(
            MatchRequestStatus.Pending,
            FutureExpiryUtc,
            currentUserId: ManagerAId);

        IReadOnlyDictionary<string, LinkDto> links = _builder.BuildMatchRequestLinks(context);

        Assert.Equal(
            [
                LinkRelations.Cancel,
                LinkRelations.OpponentTeam,
                LinkRelations.RequestingTeam,
                LinkRelations.Self
            ],
            links.Keys.OrderBy(key => key, StringComparer.Ordinal));
        Assert.Equal($"/api/v2/match-requests/{RequestId}/cancel", links[LinkRelations.Cancel].Href);
        Assert.Equal("POST", links[LinkRelations.Cancel].Method);
        Assert.DoesNotContain(LinkRelations.Accept, links.Keys);
        Assert.DoesNotContain(LinkRelations.Decline, links.Keys);
        AssertRelative(links);
    }

    [Fact]
    public void MatchRequestLinks_OmitActionsWhenExpiredOrCallerIsNotAManager()
    {
        MatchRequestLinkContext expiredOpponent = NewRequestContext(
            MatchRequestStatus.Pending,
            NowUtc,
            currentUserId: ManagerBId);
        MatchRequestLinkContext expiredRequester = NewRequestContext(
            MatchRequestStatus.Pending,
            NowUtc.AddMinutes(-1),
            currentUserId: ManagerAId);
        MatchRequestLinkContext unrelated = NewRequestContext(
            MatchRequestStatus.Pending,
            FutureExpiryUtc,
            currentUserId: OtherUserId);

        string[] expected = [LinkRelations.OpponentTeam, LinkRelations.RequestingTeam, LinkRelations.Self];
        Assert.Equal(expected, _builder.BuildMatchRequestLinks(expiredOpponent).Keys.OrderBy(key => key, StringComparer.Ordinal));
        Assert.Equal(expected, _builder.BuildMatchRequestLinks(expiredRequester).Keys.OrderBy(key => key, StringComparer.Ordinal));
        Assert.Equal(expected, _builder.BuildMatchRequestLinks(unrelated).Keys.OrderBy(key => key, StringComparer.Ordinal));
    }

    [Fact]
    public void MatchRequestLinks_IncludeMatchOnlyWhenAcceptedWithMatch()
    {
        MatchRequestLinkContext accepted = NewRequestContext(
            MatchRequestStatus.Accepted,
            FutureExpiryUtc,
            matchId: MatchId,
            currentUserId: ManagerBId);

        IReadOnlyDictionary<string, LinkDto> links = _builder.BuildMatchRequestLinks(accepted);

        Assert.Equal(
            [
                LinkRelations.Match,
                LinkRelations.OpponentTeam,
                LinkRelations.RequestingTeam,
                LinkRelations.Self
            ],
            links.Keys.OrderBy(key => key, StringComparer.Ordinal));
        Assert.Equal($"/api/v2/matches/{MatchId}", links[LinkRelations.Match].Href);
        Assert.Equal("GET", links[LinkRelations.Match].Method);

        MatchRequestLinkContext acceptedWithoutMatch = NewRequestContext(
            MatchRequestStatus.Accepted,
            FutureExpiryUtc,
            currentUserId: ManagerBId);
        Assert.DoesNotContain(LinkRelations.Match, _builder.BuildMatchRequestLinks(acceptedWithoutMatch).Keys);

        MatchRequestLinkContext declined = NewRequestContext(
            MatchRequestStatus.Declined,
            FutureExpiryUtc,
            currentUserId: ManagerBId);
        Assert.Equal(
            [LinkRelations.OpponentTeam, LinkRelations.RequestingTeam, LinkRelations.Self],
            _builder.BuildMatchRequestLinks(declined).Keys.OrderBy(key => key, StringComparer.Ordinal));
    }

    [Fact]
    public void MatchLinks_AllowCancelOnlyForTeamManagersWhenScheduledOrConfirmed()
    {
        MatchLinkContext scheduledForManagerA = NewMatchContext(MatchStatus.Scheduled, ManagerAId);
        MatchLinkContext confirmedForManagerB = NewMatchContext(MatchStatus.Confirmed, ManagerBId);

        foreach (MatchLinkContext context in new[] { scheduledForManagerA, confirmedForManagerB })
        {
            IReadOnlyDictionary<string, LinkDto> links = _builder.BuildMatchLinks(context);
            Assert.Equal(
                [
                    LinkRelations.Cancel,
                    LinkRelations.Request,
                    LinkRelations.Self,
                    LinkRelations.TeamA,
                    LinkRelations.TeamB
                ],
                links.Keys.OrderBy(key => key, StringComparer.Ordinal));
            Assert.Equal($"/api/v2/matches/{MatchId}/cancel", links[LinkRelations.Cancel].Href);
            Assert.Equal("POST", links[LinkRelations.Cancel].Method);
            Assert.Equal($"/api/v2/match-requests/{RequestId}", links[LinkRelations.Request].Href);
            Assert.Equal($"/api/v2/teams/{TeamAId}", links[LinkRelations.TeamA].Href);
            Assert.Equal($"/api/v2/teams/{TeamBId}", links[LinkRelations.TeamB].Href);
            AssertRelative(links);
        }

        string[] expectedWithoutCancel =
        [
            LinkRelations.Request,
            LinkRelations.Self,
            LinkRelations.TeamA,
            LinkRelations.TeamB
        ];
        Assert.Equal(
            expectedWithoutCancel,
            _builder.BuildMatchLinks(NewMatchContext(MatchStatus.Completed, ManagerAId))
                .Keys.OrderBy(key => key, StringComparer.Ordinal));
        Assert.Equal(
            expectedWithoutCancel,
            _builder.BuildMatchLinks(NewMatchContext(MatchStatus.Cancelled, ManagerBId))
                .Keys.OrderBy(key => key, StringComparer.Ordinal));
        Assert.Equal(
            expectedWithoutCancel,
            _builder.BuildMatchLinks(NewMatchContext(MatchStatus.Scheduled, OtherUserId))
                .Keys.OrderBy(key => key, StringComparer.Ordinal));
    }

    [Fact]
    public void DtoSerialization_UsesLinksPropertyNameAndHrefField()
    {
        var dto = new DiscoveryTeamDto
        {
            Id = TeamAId,
            Name = "Alpha FC",
            Links = _builder.BuildDiscoveryTeamLinks(TeamAId)
        };

        string json = JsonSerializer.Serialize(dto, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Contains("\"_links\"", json);
        Assert.Contains("\"href\"", json);
        Assert.Contains("\"method\"", json);
    }

    private static MatchRequestLinkContext NewRequestContext(
        MatchRequestStatus status,
        DateTime expiresAtUtc,
        Guid? matchId = null,
        Guid? currentUserId = null)
    {
        return new MatchRequestLinkContext(
            RequestId,
            TeamAId,
            TeamBId,
            status,
            expiresAtUtc,
            matchId,
            currentUserId ?? ManagerBId,
            ManagerAId,
            ManagerBId,
            NowUtc);
    }

    private static MatchLinkContext NewMatchContext(MatchStatus status, Guid currentUserId)
    {
        return new MatchLinkContext(
            MatchId,
            TeamAId,
            TeamBId,
            RequestId,
            status,
            currentUserId,
            ManagerAId,
            ManagerBId);
    }

    private static void AssertRelative(IReadOnlyDictionary<string, LinkDto> links)
    {
        foreach (LinkDto link in links.Values)
        {
            Assert.StartsWith("/api/v2/", link.Href);
            Assert.DoesNotContain("://", link.Href);
            Assert.True(Uri.TryCreate(link.Href, UriKind.Relative, out _));
        }
    }
}

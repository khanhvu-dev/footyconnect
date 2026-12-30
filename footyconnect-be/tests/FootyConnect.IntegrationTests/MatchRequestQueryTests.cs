using System.Net;
using System.Net.Http;
using System.Text.Json;
using FootyConnect.Application.Common;
using FootyConnect.Application.Common.Links;
using FootyConnect.Application.Common.Results;
using FootyConnect.Application.MatchRequests.DTOs;
using FootyConnect.Application.MatchRequests.Get;
using FootyConnect.Application.MatchRequests.List;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;
using FootyConnect.IntegrationTests.Infrastructure;
using FootyConnect.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FootyConnect.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class MatchRequestQueryTests(SqlServerFixture sqlServerFixture) : IAsyncLifetime
{
    private ApiFactory _factory = null!;

    public async Task InitializeAsync()
    {
        _factory = new ApiFactory(sqlServerFixture.ConnectionString);
        await DatabaseReset.MigrateAndClearAsync(_factory.Services);
    }

    public Task DisposeAsync()
    {
        _factory.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task List_FiltersByManagedTeamsDirectionStatusAndPaging()
    {
        TestData data = await SeedAsync();
        SeededRequests requests = await SeedRequestsAsync(data);

        Result<PagedResult<MatchRequestDto>> allResult = await ListAsync(
            new GetMatchRequestsQuery(data.ManagerA.Id));

        Assert.True(allResult.IsSuccess);
        Assert.Equal(5, allResult.Value.Total);
        Assert.Equal(1, allResult.Value.Page);
        Assert.Equal(20, allResult.Value.PageSize);
        Assert.Equal(5, allResult.Value.Items.Count);
        Assert.DoesNotContain(allResult.Value.Items, item => item.Id == requests.Unrelated.Id);
        Assert.Equal(
            [
                requests.Accepted.Id,
                requests.Declined.Id,
                requests.ExpiredPending.Id,
                requests.IncomingPending.Id,
                requests.OutgoingPending.Id
            ],
            allResult.Value.Items.Select(item => item.Id).ToArray());

        MatchRequestDto expiredDto = allResult.Value.Items.Single(item => item.Id == requests.ExpiredPending.Id);
        Assert.Equal(MatchRequestStatus.Expired, expiredDto.Status);
        Assert.Equal(
            [LinkRelations.OpponentTeam, LinkRelations.RequestingTeam, LinkRelations.Self],
            expiredDto.Links.Keys.OrderBy(key => key, StringComparer.Ordinal));

        MatchRequestDto acceptedDto = allResult.Value.Items.Single(item => item.Id == requests.Accepted.Id);
        Assert.Equal(MatchRequestStatus.Accepted, acceptedDto.Status);
        Assert.NotNull(acceptedDto.Match);
        Assert.Equal(requests.AcceptedMatch.Id, acceptedDto.Match.Id);
        Assert.Contains(LinkRelations.Match, acceptedDto.Links.Keys);
        Assert.DoesNotContain(LinkRelations.Cancel, acceptedDto.Links.Keys);

        MatchRequestDto incomingDto = allResult.Value.Items.Single(item => item.Id == requests.IncomingPending.Id);
        Assert.Contains(LinkRelations.Accept, incomingDto.Links.Keys);
        Assert.Contains(LinkRelations.Decline, incomingDto.Links.Keys);
        Assert.DoesNotContain(LinkRelations.Cancel, incomingDto.Links.Keys);

        MatchRequestDto outgoingDto = allResult.Value.Items.Single(item => item.Id == requests.OutgoingPending.Id);
        Assert.Contains(LinkRelations.Cancel, outgoingDto.Links.Keys);
        Assert.DoesNotContain(LinkRelations.Accept, outgoingDto.Links.Keys);

        Result<PagedResult<MatchRequestDto>> outgoingResult = await ListAsync(
            new GetMatchRequestsQuery(data.ManagerA.Id, MatchRequestDirection.Outgoing));
        Assert.True(outgoingResult.IsSuccess);
        Assert.Equal(3, outgoingResult.Value.Total);
        Assert.Equal(
            [requests.Accepted.Id, requests.ExpiredPending.Id, requests.OutgoingPending.Id],
            outgoingResult.Value.Items.Select(item => item.Id).ToArray());

        Result<PagedResult<MatchRequestDto>> incomingResult = await ListAsync(
            new GetMatchRequestsQuery(data.ManagerA.Id, MatchRequestDirection.Incoming));
        Assert.True(incomingResult.IsSuccess);
        Assert.Equal(2, incomingResult.Value.Total);
        Assert.Equal(
            [requests.Declined.Id, requests.IncomingPending.Id],
            incomingResult.Value.Items.Select(item => item.Id).ToArray());

        Result<PagedResult<MatchRequestDto>> pendingResult = await ListAsync(
            new GetMatchRequestsQuery(data.ManagerA.Id, Status: MatchRequestStatus.Pending));
        Assert.True(pendingResult.IsSuccess);
        Assert.Equal(2, pendingResult.Value.Total);
        Assert.DoesNotContain(pendingResult.Value.Items, item => item.Id == requests.ExpiredPending.Id);
        Assert.All(pendingResult.Value.Items, item => Assert.Equal(MatchRequestStatus.Pending, item.Status));

        Result<PagedResult<MatchRequestDto>> expiredResult = await ListAsync(
            new GetMatchRequestsQuery(data.ManagerA.Id, Status: MatchRequestStatus.Expired));
        Assert.True(expiredResult.IsSuccess);
        MatchRequestDto expiredItem = Assert.Single(expiredResult.Value.Items);
        Assert.Equal(requests.ExpiredPending.Id, expiredItem.Id);
        Assert.Equal(MatchRequestStatus.Expired, expiredItem.Status);

        Result<PagedResult<MatchRequestDto>> acceptedResult = await ListAsync(
            new GetMatchRequestsQuery(data.ManagerA.Id, Status: MatchRequestStatus.Accepted));
        Assert.True(acceptedResult.IsSuccess);
        Assert.Equal(requests.Accepted.Id, Assert.Single(acceptedResult.Value.Items).Id);

        Result<PagedResult<MatchRequestDto>> declinedResult = await ListAsync(
            new GetMatchRequestsQuery(data.ManagerA.Id, Status: MatchRequestStatus.Declined));
        Assert.True(declinedResult.IsSuccess);
        Assert.Equal(requests.Declined.Id, Assert.Single(declinedResult.Value.Items).Id);

        Result<PagedResult<MatchRequestDto>> cancelledResult = await ListAsync(
            new GetMatchRequestsQuery(data.ManagerA.Id, Status: MatchRequestStatus.Cancelled));
        Assert.True(cancelledResult.IsSuccess);
        Assert.Empty(cancelledResult.Value.Items);
        Assert.Equal(0, cancelledResult.Value.Total);

        Result<PagedResult<MatchRequestDto>> firstPageResult = await ListAsync(
            new GetMatchRequestsQuery(data.ManagerA.Id, Page: 1, PageSize: 2));
        Assert.True(firstPageResult.IsSuccess);
        Assert.Equal(5, firstPageResult.Value.Total);
        Assert.Equal(2, firstPageResult.Value.Items.Count);
        Assert.Equal(
            [requests.Accepted.Id, requests.Declined.Id],
            firstPageResult.Value.Items.Select(item => item.Id).ToArray());
        Assert.Equal(
            [LinkRelations.Next, LinkRelations.Self],
            firstPageResult.Value.Links.Keys.OrderBy(key => key, StringComparer.Ordinal));
        Assert.Contains("page=1&pageSize=2", firstPageResult.Value.Links[LinkRelations.Self].Href);
        Assert.Contains("page=2", firstPageResult.Value.Links[LinkRelations.Next].Href);

        Result<PagedResult<MatchRequestDto>> thirdPageResult = await ListAsync(
            new GetMatchRequestsQuery(data.ManagerA.Id, Page: 3, PageSize: 2));
        Assert.True(thirdPageResult.IsSuccess);
        Assert.Equal(requests.OutgoingPending.Id, Assert.Single(thirdPageResult.Value.Items).Id);
        Assert.Equal(
            [LinkRelations.Prev, LinkRelations.Self],
            thirdPageResult.Value.Links.Keys.OrderBy(key => key, StringComparer.Ordinal));
        Assert.Contains("page=2", thirdPageResult.Value.Links[LinkRelations.Prev].Href);

        Result<PagedResult<MatchRequestDto>> memberResult = await ListAsync(
            new GetMatchRequestsQuery(data.SquadMemberA1.Id));
        Assert.True(memberResult.IsSuccess);
        Assert.Empty(memberResult.Value.Items);
        Assert.Equal(0, memberResult.Value.Total);

        Result<PagedResult<MatchRequestDto>> oversizedResult = await ListAsync(
            new GetMatchRequestsQuery(data.ManagerA.Id, PageSize: 51));
        Assert.True(oversizedResult.IsFailure);
        Assert.Equal(ErrorType.ValidationError, oversizedResult.Error.Code);

        Result<PagedResult<MatchRequestDto>> invalidPageResult = await ListAsync(
            new GetMatchRequestsQuery(data.ManagerA.Id, Page: 0));
        Assert.True(invalidPageResult.IsFailure);
        Assert.Equal(ErrorType.ValidationError, invalidPageResult.Error.Code);
    }

    [Fact]
    public async Task Get_AppliesLazyExpiryLinksAndManagerAuthorization()
    {
        TestData data = await SeedAsync();
        SeededRequests requests = await SeedRequestsAsync(data);

        Result<MatchRequestDto> expiredOpponent = await GetAsync(requests.ExpiredPending.Id, data.ManagerB.Id);
        Assert.True(expiredOpponent.IsSuccess);
        Assert.Equal(MatchRequestStatus.Expired, expiredOpponent.Value.Status);
        Assert.Equal(
            [LinkRelations.OpponentTeam, LinkRelations.RequestingTeam, LinkRelations.Self],
            expiredOpponent.Value.Links.Keys.OrderBy(key => key, StringComparer.Ordinal));

        Result<MatchRequestDto> accepted = await GetAsync(requests.Accepted.Id, data.ManagerA.Id);
        Assert.True(accepted.IsSuccess);
        Assert.Equal(MatchRequestStatus.Accepted, accepted.Value.Status);
        Assert.NotNull(accepted.Value.Match);
        Assert.Equal(requests.AcceptedMatch.Id, accepted.Value.Match.Id);
        Assert.Equal(
            [
                LinkRelations.Match,
                LinkRelations.OpponentTeam,
                LinkRelations.RequestingTeam,
                LinkRelations.Self
            ],
            accepted.Value.Links.Keys.OrderBy(key => key, StringComparer.Ordinal));
        Assert.Equal(
            $"/api/v2/matches/{requests.AcceptedMatch.Id}",
            accepted.Value.Links[LinkRelations.Match].Href);

        Result<MatchRequestDto> incoming = await GetAsync(requests.OutgoingPending.Id, data.ManagerB.Id);
        Assert.True(incoming.IsSuccess);
        Assert.Contains(LinkRelations.Accept, incoming.Value.Links.Keys);
        Assert.Contains(LinkRelations.Decline, incoming.Value.Links.Keys);
        Assert.DoesNotContain(LinkRelations.Cancel, incoming.Value.Links.Keys);

        Result<MatchRequestDto> outgoing = await GetAsync(requests.OutgoingPending.Id, data.ManagerA.Id);
        Assert.True(outgoing.IsSuccess);
        Assert.Contains(LinkRelations.Cancel, outgoing.Value.Links.Keys);
        Assert.DoesNotContain(LinkRelations.Accept, outgoing.Value.Links.Keys);

        Result<MatchRequestDto> member = await GetAsync(requests.OutgoingPending.Id, data.SquadMemberA1.Id);
        Assert.True(member.IsFailure);
        Assert.Equal(ErrorType.ForbiddenError, member.Error.Code);

        Result<MatchRequestDto> missing = await GetAsync(Guid.NewGuid(), data.ManagerA.Id);
        Assert.True(missing.IsFailure);
        Assert.Equal(ErrorType.NotFoundError, missing.Error.Code);
    }

    [Fact]
    public async Task MatchRequestsV2Endpoints_ListGetAndAuthorization()
    {
        TestData data = await SeedAsync();
        SeededRequests requests = await SeedRequestsAsync(data);
        using HttpClient managerAClient = _factory.CreateClientFor(data.ManagerA.Id);
        using HttpClient managerBClient = _factory.CreateClientFor(data.ManagerB.Id);
        using HttpClient memberClient = _factory.CreateClientFor(data.SquadMemberA1.Id);
        using HttpClient anonymousClient = _factory.CreateAnonymousClient();

        HttpResponseMessage listResponse = await managerAClient.GetAsync(
            "/api/v2/match-requests?direction=Outgoing");
        string listBody = await listResponse.Content.ReadAsStringAsync();
        Assert.True(listResponse.StatusCode == HttpStatusCode.OK, listBody);
        using JsonDocument listDocument = JsonDocument.Parse(listBody);
        JsonElement listRoot = listDocument.RootElement;
        Assert.True(listRoot.GetProperty("isSuccess").GetBoolean());
        JsonElement page = listRoot.GetProperty("value");
        Assert.Equal(3, page.GetProperty("total").GetInt32());
        Assert.Equal(1, page.GetProperty("page").GetInt32());
        Assert.Equal(20, page.GetProperty("pageSize").GetInt32());
        Assert.Equal(
            "/api/v2/match-requests?direction=Outgoing&page=1&pageSize=20",
            page.GetProperty("_links").GetProperty("self").GetProperty("href").GetString());
        JsonElement firstItem = page.GetProperty("items")[0];
        Assert.Equal(requests.Accepted.Id, firstItem.GetProperty("id").GetGuid());
        Assert.Equal(MatchRequestStatus.Accepted, (MatchRequestStatus)firstItem.GetProperty("status").GetInt32());
        Assert.Equal(
            requests.AcceptedMatch.Id,
            firstItem.GetProperty("match").GetProperty("id").GetGuid());

        HttpResponseMessage getResponse = await managerBClient.GetAsync(
            $"/api/v2/match-requests/{requests.OutgoingPending.Id}");
        string getBody = await getResponse.Content.ReadAsStringAsync();
        Assert.True(getResponse.StatusCode == HttpStatusCode.OK, getBody);
        using JsonDocument getDocument = JsonDocument.Parse(getBody);
        JsonElement getValue = getDocument.RootElement.GetProperty("value");
        Assert.Equal(requests.OutgoingPending.Id, getValue.GetProperty("id").GetGuid());
        Assert.Equal((int)MatchRequestStatus.Pending, getValue.GetProperty("status").GetInt32());
        JsonElement getLinks = getValue.GetProperty("_links");
        Assert.Equal(
            $"/api/v2/match-requests/{requests.OutgoingPending.Id}/accept",
            getLinks.GetProperty("accept").GetProperty("href").GetString());
        Assert.Equal(
            $"/api/v2/match-requests/{requests.OutgoingPending.Id}/decline",
            getLinks.GetProperty("decline").GetProperty("href").GetString());

        HttpResponseMessage memberResponse = await memberClient.GetAsync(
            $"/api/v2/match-requests/{requests.OutgoingPending.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, memberResponse.StatusCode);

        HttpResponseMessage anonymousResponse = await anonymousClient.GetAsync("/api/v2/match-requests");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);

        HttpResponseMessage invalidResponse = await managerAClient.GetAsync(
            "/api/v2/match-requests?pageSize=51");
        Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);
    }

    private async Task<Result<PagedResult<MatchRequestDto>>> ListAsync(GetMatchRequestsQuery query)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<Dispatcher>();
        return await dispatcher.DispatchAsync(query, CancellationToken.None);
    }

    private async Task<Result<MatchRequestDto>> GetAsync(Guid requestId, Guid callerId)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<Dispatcher>();
        return await dispatcher.DispatchAsync(new GetMatchRequestQuery(requestId, callerId), CancellationToken.None);
    }

    private async Task<TestData> SeedAsync()
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        return await TestData.SeedAsync(dbContext);
    }

    private async Task<SeededRequests> SeedRequestsAsync(TestData data)
    {
        DateTime nowUtc = DateTime.UtcNow;
        DateTime startUtc = new DateTime(nowUtc.Year, nowUtc.Month, nowUtc.Day, 18, 0, 0, DateTimeKind.Utc).AddDays(3);

        MatchRequest outgoingPending = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc,
            MatchRequestStatus.Pending,
            nowUtc.AddDays(1),
            nowUtc.AddMinutes(-5));
        MatchRequest incomingPending = NewRequest(
            data.TeamB.Id,
            data.TeamA.Id,
            startUtc.AddHours(2),
            MatchRequestStatus.Pending,
            nowUtc.AddDays(1),
            nowUtc.AddMinutes(-4));
        MatchRequest expiredPending = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc.AddHours(4),
            MatchRequestStatus.Pending,
            nowUtc.AddMinutes(-1),
            nowUtc.AddMinutes(-3));
        MatchRequest accepted = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc.AddHours(6),
            MatchRequestStatus.Accepted,
            nowUtc.AddDays(1),
            nowUtc.AddMinutes(-1));
        MatchRequest declined = NewRequest(
            data.TeamB.Id,
            data.TeamA.Id,
            startUtc.AddHours(8),
            MatchRequestStatus.Declined,
            nowUtc.AddDays(1),
            nowUtc.AddMinutes(-2));

        Team teamC = new()
        {
            Id = Guid.NewGuid(),
            ManagerId = data.ManagerB.Id,
            Name = "Charlie FC",
            MatchFormat = MatchFormat.FiveASide,
            SkillLevel = SkillLevel.Beginner,
            CreatedAtUtc = nowUtc
        };
        MatchRequest unrelated = NewRequest(
            teamC.Id,
            data.TeamB.Id,
            startUtc.AddHours(10),
            MatchRequestStatus.Pending,
            nowUtc.AddDays(1),
            nowUtc.AddMinutes(-6));
        Match acceptedMatch = new()
        {
            Id = Guid.NewGuid(),
            MatchRequestId = accepted.Id,
            TeamAId = accepted.RequestingTeamId,
            TeamBId = accepted.OpponentTeamId,
            StartUtc = accepted.ProposedStartUtc,
            EndUtc = accepted.ProposedEndUtc,
            MatchFormat = accepted.MatchFormat,
            Status = MatchStatus.Scheduled,
            CreatedAtUtc = nowUtc
        };

        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        dbContext.Teams.Add(teamC);
        dbContext.MatchRequests.AddRange(
            outgoingPending,
            incomingPending,
            expiredPending,
            accepted,
            declined,
            unrelated);
        dbContext.Matches.Add(acceptedMatch);
        await dbContext.SaveChangesAsync(CancellationToken.None);

        return new SeededRequests(
            outgoingPending,
            incomingPending,
            expiredPending,
            accepted,
            acceptedMatch,
            declined,
            unrelated);
    }

    private static MatchRequest NewRequest(
        Guid requestingTeamId,
        Guid opponentTeamId,
        DateTime startUtc,
        MatchRequestStatus status,
        DateTime expiresAtUtc,
        DateTime createdAtUtc)
    {
        return new MatchRequest
        {
            Id = Guid.NewGuid(),
            RequestingTeamId = requestingTeamId,
            OpponentTeamId = opponentTeamId,
            ProposedStartUtc = startUtc,
            ProposedEndUtc = startUtc.AddHours(1),
            MatchFormat = MatchFormat.FiveASide,
            Status = status,
            ExpiresAtUtc = expiresAtUtc,
            RequestedByUserId = Guid.NewGuid(),
            CreatedAtUtc = createdAtUtc
        };
    }

    private sealed record SeededRequests(
        MatchRequest OutgoingPending,
        MatchRequest IncomingPending,
        MatchRequest ExpiredPending,
        MatchRequest Accepted,
        Match AcceptedMatch,
        MatchRequest Declined,
        MatchRequest Unrelated);
}

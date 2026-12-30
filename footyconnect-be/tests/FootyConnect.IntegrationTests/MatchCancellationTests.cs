using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using FootyConnect.Application.Common;
using FootyConnect.Application.Common.Links;
using FootyConnect.Application.Common.Results;
using FootyConnect.Application.MatchRequests.Accept;
using FootyConnect.Application.MatchRequests.Create;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;
using FootyConnect.Domain.Repositories;
using FootyConnect.IntegrationTests.Infrastructure;
using FootyConnect.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FootyConnect.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class MatchCancellationTests(SqlServerFixture sqlServerFixture) : IAsyncLifetime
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

    [Theory]
    [InlineData(true, MatchStatus.Scheduled)]
    [InlineData(false, MatchStatus.Confirmed)]
    public async Task CancelMatch_ByEitherManagerCancelsMatchAndReleasesWindow(
        bool cancelByTeamAManager,
        MatchStatus initialStatus)
    {
        TestData data = await SeedAsync();
        await SetTeamFormatAsync(data.TeamB.Id, MatchFormat.FiveASide);
        DateTime startUtc = FutureStartUtc();
        DateTime endUtc = startUtc.AddHours(1);
        DateTime expiresAtUtc = DateTime.UtcNow.AddDays(1);
        MatchRequest accepted = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc,
            endUtc,
            MatchRequestStatus.Accepted,
            expiresAtUtc);
        Match match = NewMatch(
            accepted,
            startUtc,
            endUtc,
            initialStatus,
            confirmedAtUtc: initialStatus == MatchStatus.Confirmed ? DateTime.UtcNow : null);
        await SeedAsync(dbContext =>
        {
            dbContext.MatchRequests.Add(accepted);
            dbContext.Matches.Add(match);
        });

        Guid callerId = cancelByTeamAManager ? data.ManagerA.Id : data.ManagerB.Id;
        using HttpClient client = _factory.CreateClientFor(callerId);
        HttpResponseMessage response = await client.PostAsJsonAsync(
            $"/api/v2/matches/{match.Id}/cancel",
            new { reason = "Weather" });
        string body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, body);

        using JsonDocument document = JsonDocument.Parse(body);
        JsonElement value = document.RootElement.GetProperty("value");
        Assert.Equal(match.Id, value.GetProperty("id").GetGuid());
        Assert.Equal((int)MatchStatus.Cancelled, value.GetProperty("status").GetInt32());
        Assert.NotEqual(JsonValueKind.Null, value.GetProperty("cancelledAtUtc").ValueKind);
        Assert.Equal("Weather", value.GetProperty("cancellationReason").GetString());
        Assert.Equal("Alpha FC", value.GetProperty("teamA").GetProperty("name").GetString());
        Assert.Equal("Bravo FC", value.GetProperty("teamB").GetProperty("name").GetString());
        Assert.Equal(accepted.Id, value.GetProperty("request").GetProperty("id").GetGuid());
        Assert.Equal(
            (int)MatchRequestStatus.Accepted,
            value.GetProperty("request").GetProperty("status").GetInt32());

        JsonElement links = value.GetProperty("_links");
        Assert.Equal(
            [
                LinkRelations.Request,
                LinkRelations.Self,
                LinkRelations.TeamA,
                LinkRelations.TeamB
            ],
            links.EnumerateObject()
                .Select(property => property.Name)
                .OrderBy(name => name, StringComparer.Ordinal));
        Assert.Equal($"/api/v2/matches/{match.Id}", links.GetProperty("self").GetProperty("href").GetString());
        Assert.Equal($"/api/v2/match-requests/{accepted.Id}", links.GetProperty("request").GetProperty("href").GetString());
        Assert.False(links.TryGetProperty("cancel", out _));

        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        Match stored = await dbContext.Matches.SingleAsync(candidate => candidate.Id == match.Id);
        Assert.Equal(MatchStatus.Cancelled, stored.Status);
        Assert.NotNull(stored.CancelledAtUtc);
        Assert.Equal(callerId, stored.CancelledByUserId);
        Assert.Equal("Weather", stored.CancellationReason);

        IMatchRepository matchRepository = scope.ServiceProvider.GetRequiredService<IMatchRepository>();
        Assert.False(await matchRepository.HasOverlappingMatchAsync(data.TeamA.Id, startUtc, endUtc));
        Assert.False(await matchRepository.HasOverlappingMatchAsync(data.TeamB.Id, startUtc, endUtc));

        Dispatcher dispatcher = scope.ServiceProvider.GetRequiredService<Dispatcher>();
        Result<FootyConnect.Application.MatchRequests.DTOs.MatchRequestDto> newRequest =
            await dispatcher.DispatchAsync(
                new CreateMatchRequestCommand(
                    data.ManagerA.Id,
                    data.TeamA.Id,
                    data.TeamB.Id,
                    startUtc,
                    endUtc,
                    MatchFormat.FiveASide,
                    "Rescheduled"),
                CancellationToken.None);
        Assert.True(newRequest.IsSuccess);

        Result acceptResult = await dispatcher.DispatchAsync(
            new AcceptMatchRequestCommand(newRequest.Value.Id, data.ManagerB.Id),
            CancellationToken.None);
        Assert.True(acceptResult.IsSuccess);
        Assert.Equal(2, await dbContext.Matches.CountAsync());
    }

    [Fact]
    public async Task CancelMatch_AllowsEmptyBodyAndStoresNoReason()
    {
        TestData data = await SeedAsync();
        DateTime startUtc = FutureStartUtc();
        MatchRequest accepted = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc,
            startUtc.AddHours(1),
            MatchRequestStatus.Accepted,
            DateTime.UtcNow.AddDays(1));
        Match match = NewMatch(
            accepted,
            accepted.ProposedStartUtc,
            accepted.ProposedEndUtc,
            MatchStatus.Scheduled);
        await SeedAsync(dbContext =>
        {
            dbContext.MatchRequests.Add(accepted);
            dbContext.Matches.Add(match);
        });

        using HttpClient client = _factory.CreateClientFor(data.ManagerA.Id);
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/v2/matches/{match.Id}/cancel");
        HttpResponseMessage response = await client.SendAsync(request);
        string body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, body);
        using JsonDocument document = JsonDocument.Parse(body);
        JsonElement value = document.RootElement.GetProperty("value");
        Assert.Equal((int)MatchStatus.Cancelled, value.GetProperty("status").GetInt32());
        Assert.Equal(JsonValueKind.Null, value.GetProperty("cancellationReason").ValueKind);
    }

    [Fact]
    public async Task CancelMatch_RejectsNonManagerCompletedCancelledMissingAndLongReason()
    {
        TestData data = await SeedAsync();
        DateTime startUtc = FutureStartUtc();
        MatchRequest scheduledRequest = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc,
            startUtc.AddHours(1),
            MatchRequestStatus.Accepted,
            DateTime.UtcNow.AddDays(1));
        Match scheduledMatch = NewMatch(
            scheduledRequest,
            startUtc,
            startUtc.AddHours(1),
            MatchStatus.Scheduled);
        MatchRequest completedRequest = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc.AddHours(2),
            startUtc.AddHours(3),
            MatchRequestStatus.Accepted,
            DateTime.UtcNow.AddDays(1));
        Match completedMatch = NewMatch(
            completedRequest,
            startUtc.AddHours(2),
            startUtc.AddHours(3),
            MatchStatus.Completed);
        MatchRequest cancelledRequest = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc.AddHours(4),
            startUtc.AddHours(5),
            MatchRequestStatus.Accepted,
            DateTime.UtcNow.AddDays(1));
        DateTime previousCancelledAtUtc = DateTime.UtcNow.AddHours(-1);
        Match cancelledMatch = NewMatch(
            cancelledRequest,
            startUtc.AddHours(4),
            startUtc.AddHours(5),
            MatchStatus.Cancelled);
        cancelledMatch.CancelledAtUtc = previousCancelledAtUtc;
        cancelledMatch.CancelledByUserId = data.ManagerA.Id;
        cancelledMatch.CancellationReason = "Existing cancellation";
        await SeedAsync(dbContext =>
        {
            dbContext.MatchRequests.AddRange(scheduledRequest, completedRequest, cancelledRequest);
            dbContext.Matches.AddRange(scheduledMatch, completedMatch, cancelledMatch);
        });

        using HttpClient managerAClient = _factory.CreateClientFor(data.ManagerA.Id);
        using HttpClient memberClient = _factory.CreateClientFor(data.SquadMemberA1.Id);

        HttpResponseMessage completedResponse = await managerAClient.PostAsJsonAsync(
            $"/api/v2/matches/{completedMatch.Id}/cancel",
            new { reason = "Too late" });
        Assert.Equal(HttpStatusCode.Conflict, completedResponse.StatusCode);

        HttpResponseMessage cancelledResponse = await managerAClient.PostAsJsonAsync(
            $"/api/v2/matches/{cancelledMatch.Id}/cancel",
            new { reason = "Again" });
        Assert.Equal(HttpStatusCode.Conflict, cancelledResponse.StatusCode);

        HttpResponseMessage forbiddenResponse = await memberClient.PostAsJsonAsync(
            $"/api/v2/matches/{scheduledMatch.Id}/cancel",
            new { reason = "Not allowed" });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenResponse.StatusCode);

        HttpResponseMessage missingResponse = await managerAClient.PostAsJsonAsync(
            $"/api/v2/matches/{Guid.NewGuid()}/cancel",
            new { reason = "Missing" });
        Assert.Equal(HttpStatusCode.NotFound, missingResponse.StatusCode);

        HttpResponseMessage longReasonResponse = await managerAClient.PostAsJsonAsync(
            $"/api/v2/matches/{scheduledMatch.Id}/cancel",
            new { reason = new string('a', 501) });
        Assert.Equal(HttpStatusCode.BadRequest, longReasonResponse.StatusCode);

        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        Match storedCompleted = await dbContext.Matches.SingleAsync(match => match.Id == completedMatch.Id);
        Assert.Equal(MatchStatus.Completed, storedCompleted.Status);
        Assert.Null(storedCompleted.CancelledAtUtc);
        Assert.Null(storedCompleted.CancellationReason);

        Match storedCancelled = await dbContext.Matches.SingleAsync(match => match.Id == cancelledMatch.Id);
        Assert.Equal(MatchStatus.Cancelled, storedCancelled.Status);
        Assert.Equal(previousCancelledAtUtc, storedCancelled.CancelledAtUtc);
        Assert.Equal("Existing cancellation", storedCancelled.CancellationReason);

        Match storedScheduled = await dbContext.Matches.SingleAsync(match => match.Id == scheduledMatch.Id);
        Assert.Equal(MatchStatus.Scheduled, storedScheduled.Status);
        Assert.Null(storedScheduled.CancelledAtUtc);
        Assert.Null(storedScheduled.CancellationReason);
    }

    [Fact]
    public async Task GetMatchEndpoint_ReturnsDetailLinksAndEnforcesManagerAuthorization()
    {
        TestData data = await SeedAsync();
        DateTime startUtc = FutureStartUtc();
        MatchRequest scheduledRequest = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc,
            startUtc.AddHours(1),
            MatchRequestStatus.Accepted,
            DateTime.UtcNow.AddDays(1));
        Match scheduledMatch = NewMatch(
            scheduledRequest,
            startUtc,
            startUtc.AddHours(1),
            MatchStatus.Scheduled);
        MatchRequest completedRequest = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc.AddHours(2),
            startUtc.AddHours(3),
            MatchRequestStatus.Accepted,
            DateTime.UtcNow.AddDays(1));
        Match completedMatch = NewMatch(
            completedRequest,
            startUtc.AddHours(2),
            startUtc.AddHours(3),
            MatchStatus.Completed);
        await SeedAsync(dbContext =>
        {
            dbContext.MatchRequests.AddRange(scheduledRequest, completedRequest);
            dbContext.Matches.AddRange(scheduledMatch, completedMatch);
        });

        using HttpClient managerAClient = _factory.CreateClientFor(data.ManagerA.Id);
        using HttpClient managerBClient = _factory.CreateClientFor(data.ManagerB.Id);
        using HttpClient memberClient = _factory.CreateClientFor(data.SquadMemberA1.Id);
        using HttpClient anonymousClient = _factory.CreateAnonymousClient();

        HttpResponseMessage response = await managerAClient.GetAsync($"/api/v2/matches/{scheduledMatch.Id}");
        string body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, body);
        using JsonDocument document = JsonDocument.Parse(body);
        JsonElement value = document.RootElement.GetProperty("value");
        Assert.Equal(scheduledMatch.Id, value.GetProperty("id").GetGuid());
        Assert.Equal(startUtc, value.GetProperty("startUtc").GetDateTime());
        Assert.Equal(startUtc.AddHours(1), value.GetProperty("endUtc").GetDateTime());
        Assert.Equal((int)MatchFormat.FiveASide, value.GetProperty("matchFormat").GetInt32());
        Assert.Equal((int)MatchStatus.Scheduled, value.GetProperty("status").GetInt32());
        Assert.Equal(JsonValueKind.Null, value.GetProperty("confirmedAtUtc").ValueKind);
        Assert.Equal(JsonValueKind.Null, value.GetProperty("cancelledAtUtc").ValueKind);
        Assert.Equal(JsonValueKind.Null, value.GetProperty("cancellationReason").ValueKind);
        JsonElement request = value.GetProperty("request");
        Assert.Equal(scheduledRequest.Id, request.GetProperty("id").GetGuid());
        Assert.Equal((int)MatchRequestStatus.Accepted, request.GetProperty("status").GetInt32());
        Assert.Equal("Alpha FC", request.GetProperty("requestingTeam").GetProperty("name").GetString());
        Assert.Equal("Bravo FC", request.GetProperty("opponentTeam").GetProperty("name").GetString());
        JsonElement links = value.GetProperty("_links");
        Assert.Contains(LinkRelations.Cancel, links.EnumerateObject().Select(property => property.Name));
        Assert.Equal(
            $"/api/v2/matches/{scheduledMatch.Id}/cancel",
            links.GetProperty("cancel").GetProperty("href").GetString());
        Assert.Equal("POST", links.GetProperty("cancel").GetProperty("method").GetString());
        Assert.Equal(
            $"/api/v2/match-requests/{scheduledRequest.Id}",
            links.GetProperty("request").GetProperty("href").GetString());

        HttpResponseMessage teamBResponse = await managerBClient.GetAsync($"/api/v2/matches/{scheduledMatch.Id}");
        Assert.Equal(HttpStatusCode.OK, teamBResponse.StatusCode);

        HttpResponseMessage completedResponse =
            await managerAClient.GetAsync($"/api/v2/matches/{completedMatch.Id}");
        string completedBody = await completedResponse.Content.ReadAsStringAsync();
        Assert.True(completedResponse.StatusCode == HttpStatusCode.OK, completedBody);
        using JsonDocument completedDocument = JsonDocument.Parse(completedBody);
        JsonElement completedLinks = completedDocument.RootElement
            .GetProperty("value")
            .GetProperty("_links");
        Assert.False(completedLinks.TryGetProperty("cancel", out _));

        HttpResponseMessage forbiddenResponse = await memberClient.GetAsync(
            $"/api/v2/matches/{scheduledMatch.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenResponse.StatusCode);

        HttpResponseMessage anonymousResponse = await anonymousClient.GetAsync(
            $"/api/v2/matches/{scheduledMatch.Id}");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);

        HttpResponseMessage missingResponse = await managerAClient.GetAsync(
            $"/api/v2/matches/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missingResponse.StatusCode);
    }

    private async Task<TestData> SeedAsync()
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        return await TestData.SeedAsync(dbContext);
    }

    private async Task SeedAsync(Action<FootyConnectDbContext> seed)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        seed(dbContext);
        await dbContext.SaveChangesAsync(CancellationToken.None);
    }

    private async Task SetTeamFormatAsync(Guid teamId, MatchFormat format)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        Team team = await dbContext.Teams.SingleAsync(candidate => candidate.Id == teamId);
        team.MatchFormat = format;
        await dbContext.SaveChangesAsync(CancellationToken.None);
    }

    private static DateTime FutureStartUtc()
    {
        DateTime now = DateTime.UtcNow;
        return new DateTime(now.Year, now.Month, now.Day, 18, 0, 0, DateTimeKind.Utc).AddDays(3);
    }

    private static MatchRequest NewRequest(
        Guid requestingTeamId,
        Guid opponentTeamId,
        DateTime startUtc,
        DateTime endUtc,
        MatchRequestStatus status,
        DateTime expiresAtUtc)
    {
        return new MatchRequest
        {
            Id = Guid.NewGuid(),
            RequestingTeamId = requestingTeamId,
            OpponentTeamId = opponentTeamId,
            ProposedStartUtc = startUtc,
            ProposedEndUtc = endUtc,
            MatchFormat = MatchFormat.FiveASide,
            Status = status,
            ExpiresAtUtc = expiresAtUtc,
            RequestedByUserId = Guid.NewGuid(),
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    private static Match NewMatch(
        MatchRequest request,
        DateTime startUtc,
        DateTime endUtc,
        MatchStatus status,
        DateTime? confirmedAtUtc = null)
    {
        return new Match
        {
            Id = Guid.NewGuid(),
            MatchRequestId = request.Id,
            TeamAId = request.RequestingTeamId,
            TeamBId = request.OpponentTeamId,
            StartUtc = startUtc,
            EndUtc = endUtc,
            MatchFormat = request.MatchFormat,
            Status = status,
            ConfirmedAtUtc = confirmedAtUtc,
            CreatedAtUtc = DateTime.UtcNow
        };
    }
}

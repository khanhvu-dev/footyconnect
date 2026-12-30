using System.Net;
using System.Net.Http;
using System.Text.Json;
using FootyConnect.Application.Common;
using FootyConnect.Application.Common.Links;
using FootyConnect.Application.Common.Results;
using FootyConnect.Application.MatchRequests.Accept;
using FootyConnect.Application.MatchRequests.Cancel;
using FootyConnect.Application.MatchRequests.Decline;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;
using FootyConnect.IntegrationTests.Infrastructure;
using FootyConnect.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FootyConnect.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class MatchRequestDecisionTests(SqlServerFixture sqlServerFixture) : IAsyncLifetime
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
    public async Task DecisionEndpoints_AcceptAndDeclineReturnUpdatedRequestWithLinks()
    {
        TestData data = await SeedAsync();
        DateTime startUtc = FutureStartUtc();
        DateTime expiresAtUtc = DateTime.UtcNow.AddDays(1);
        MatchRequest toAccept = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc,
            MatchRequestStatus.Pending,
            expiresAtUtc);
        MatchRequest toDecline = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc.AddHours(2),
            MatchRequestStatus.Pending,
            expiresAtUtc);
        await SeedAsync(dbContext => dbContext.MatchRequests.AddRange(toAccept, toDecline));

        using HttpClient managerBClient = _factory.CreateClientFor(data.ManagerB.Id);
        HttpResponseMessage acceptResponse = await managerBClient.PostAsync(
            $"/api/v2/match-requests/{toAccept.Id}/accept",
            content: null);
        string acceptBody = await acceptResponse.Content.ReadAsStringAsync();
        Assert.True(acceptResponse.StatusCode == HttpStatusCode.OK, acceptBody);
        using JsonDocument acceptDocument = JsonDocument.Parse(acceptBody);
        JsonElement acceptValue = acceptDocument.RootElement.GetProperty("value");
        Assert.Equal(toAccept.Id, acceptValue.GetProperty("id").GetGuid());
        Assert.Equal((int)MatchRequestStatus.Accepted, acceptValue.GetProperty("status").GetInt32());
        Assert.NotEqual(JsonValueKind.Null, acceptValue.GetProperty("respondedAtUtc").ValueKind);
        Guid matchId = acceptValue.GetProperty("match").GetProperty("id").GetGuid();
        JsonElement acceptLinks = acceptValue.GetProperty("_links");
        Assert.Equal(
            $"/api/v2/matches/{matchId}",
            acceptLinks.GetProperty("match").GetProperty("href").GetString());
        Assert.Equal("GET", acceptLinks.GetProperty("match").GetProperty("method").GetString());
        Assert.False(acceptLinks.TryGetProperty("accept", out _));
        Assert.False(acceptLinks.TryGetProperty("decline", out _));
        Assert.False(acceptLinks.TryGetProperty("cancel", out _));

        HttpResponseMessage declineResponse = await managerBClient.PostAsync(
            $"/api/v2/match-requests/{toDecline.Id}/decline",
            content: null);
        string declineBody = await declineResponse.Content.ReadAsStringAsync();
        Assert.True(declineResponse.StatusCode == HttpStatusCode.OK, declineBody);
        using JsonDocument declineDocument = JsonDocument.Parse(declineBody);
        JsonElement declineValue = declineDocument.RootElement.GetProperty("value");
        Assert.Equal(toDecline.Id, declineValue.GetProperty("id").GetGuid());
        Assert.Equal((int)MatchRequestStatus.Declined, declineValue.GetProperty("status").GetInt32());
        Assert.False(declineValue.TryGetProperty("match", out _));
        Assert.Equal(
            [LinkRelations.OpponentTeam, LinkRelations.RequestingTeam, LinkRelations.Self],
            declineValue.GetProperty("_links").EnumerateObject()
                .Select(property => property.Name)
                .OrderBy(name => name, StringComparer.Ordinal));

        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        MatchRequest storedAccepted = await dbContext.MatchRequests.SingleAsync(request => request.Id == toAccept.Id);
        Assert.Equal(MatchRequestStatus.Accepted, storedAccepted.Status);
        Assert.Equal(data.ManagerB.Id, storedAccepted.RespondedByUserId);
        Assert.NotNull(storedAccepted.RespondedAtUtc);
        Assert.Equal(1, await dbContext.Matches.CountAsync());

        MatchRequest storedDeclined = await dbContext.MatchRequests.SingleAsync(request => request.Id == toDecline.Id);
        Assert.Equal(MatchRequestStatus.Declined, storedDeclined.Status);
        Assert.Equal(data.ManagerB.Id, storedDeclined.RespondedByUserId);
        Assert.NotNull(storedDeclined.RespondedAtUtc);
    }

    [Fact]
    public async Task Decline_RejectsWrongManagerExpiredAndNonPendingRequests()
    {
        TestData data = await SeedAsync();
        DateTime startUtc = FutureStartUtc();
        DateTime expiresAtUtc = DateTime.UtcNow.AddDays(1);
        MatchRequest pending = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc,
            MatchRequestStatus.Pending,
            expiresAtUtc);
        MatchRequest expiredPending = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc.AddHours(2),
            MatchRequestStatus.Pending,
            DateTime.UtcNow.AddMinutes(-1));
        MatchRequest alreadyDeclined = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc.AddHours(4),
            MatchRequestStatus.Declined,
            expiresAtUtc);
        MatchRequest alreadyCancelled = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc.AddHours(6),
            MatchRequestStatus.Cancelled,
            expiresAtUtc);
        MatchRequest alreadyAccepted = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc.AddHours(8),
            MatchRequestStatus.Accepted,
            expiresAtUtc);
        MatchRequest alreadyExpired = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc.AddHours(10),
            MatchRequestStatus.Expired,
            expiresAtUtc);
        await SeedAsync(dbContext => dbContext.MatchRequests.AddRange(
            pending,
            expiredPending,
            alreadyDeclined,
            alreadyCancelled,
            alreadyAccepted,
            alreadyExpired));

        Result requester = await DeclineAsync(pending.Id, data.ManagerA.Id);
        AssertFailure(requester, ErrorType.ForbiddenError);

        Result member = await DeclineAsync(pending.Id, data.SquadMemberB1.Id);
        AssertFailure(member, ErrorType.ForbiddenError);

        Result expired = await DeclineAsync(expiredPending.Id, data.ManagerB.Id);
        AssertFailure(expired, ErrorType.ConflictError);

        foreach (MatchRequest nonPending in new[]
                 {
                     alreadyDeclined,
                     alreadyCancelled,
                     alreadyAccepted,
                     alreadyExpired
                 })
        {
            Result result = await DeclineAsync(nonPending.Id, data.ManagerB.Id);
            AssertFailure(result, ErrorType.ConflictError);
        }

        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        Assert.Equal(
            MatchRequestStatus.Pending,
            (await dbContext.MatchRequests.SingleAsync(request => request.Id == pending.Id)).Status);
        Assert.Null(
            (await dbContext.MatchRequests.SingleAsync(request => request.Id == pending.Id)).RespondedAtUtc);
        Assert.Equal(
            MatchRequestStatus.Pending,
            (await dbContext.MatchRequests.SingleAsync(request => request.Id == expiredPending.Id)).Status);
        Assert.Equal(0, await dbContext.Matches.CountAsync());
    }

    [Fact]
    public async Task CancelRequestEndpoint_CancelsPendingRequestAndReturnsLinks()
    {
        TestData data = await SeedAsync();
        DateTime startUtc = FutureStartUtc();
        MatchRequest pending = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc,
            MatchRequestStatus.Pending,
            DateTime.UtcNow.AddDays(1));
        await SeedAsync(dbContext => dbContext.MatchRequests.Add(pending));

        using HttpClient managerAClient = _factory.CreateClientFor(data.ManagerA.Id);
        HttpResponseMessage response = await managerAClient.PostAsync(
            $"/api/v2/match-requests/{pending.Id}/cancel",
            content: null);
        string body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, body);
        using JsonDocument document = JsonDocument.Parse(body);
        JsonElement value = document.RootElement.GetProperty("value");
        Assert.Equal(pending.Id, value.GetProperty("id").GetGuid());
        Assert.Equal((int)MatchRequestStatus.Cancelled, value.GetProperty("status").GetInt32());
        Assert.NotEqual(JsonValueKind.Null, value.GetProperty("respondedAtUtc").ValueKind);
        Assert.Equal(
            [LinkRelations.OpponentTeam, LinkRelations.RequestingTeam, LinkRelations.Self],
            value.GetProperty("_links").EnumerateObject()
                .Select(property => property.Name)
                .OrderBy(name => name, StringComparer.Ordinal));

        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        MatchRequest stored = await dbContext.MatchRequests.SingleAsync(request => request.Id == pending.Id);
        Assert.Equal(MatchRequestStatus.Cancelled, stored.Status);
        Assert.Equal(data.ManagerA.Id, stored.RespondedByUserId);
        Assert.NotNull(stored.RespondedAtUtc);
        Assert.Equal(0, await dbContext.Matches.CountAsync());
    }

    [Fact]
    public async Task CancelRequest_RejectsWrongManagerExpiredAndNonPendingRequests()
    {
        TestData data = await SeedAsync();
        DateTime startUtc = FutureStartUtc();
        DateTime expiresAtUtc = DateTime.UtcNow.AddDays(1);
        MatchRequest pending = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc,
            MatchRequestStatus.Pending,
            expiresAtUtc);
        MatchRequest expiredPending = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc.AddHours(2),
            MatchRequestStatus.Pending,
            DateTime.UtcNow.AddMinutes(-1));
        MatchRequest accepted = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc.AddHours(4),
            MatchRequestStatus.Accepted,
            expiresAtUtc);
        MatchRequest declined = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc.AddHours(6),
            MatchRequestStatus.Declined,
            expiresAtUtc);
        MatchRequest cancelled = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc.AddHours(8),
            MatchRequestStatus.Cancelled,
            expiresAtUtc);
        MatchRequest expired = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc.AddHours(10),
            MatchRequestStatus.Expired,
            expiresAtUtc);
        await SeedAsync(dbContext => dbContext.MatchRequests.AddRange(
            pending,
            expiredPending,
            accepted,
            declined,
            cancelled,
            expired));

        Result opponent = await CancelRequestAsync(pending.Id, data.ManagerB.Id);
        AssertFailure(opponent, ErrorType.ForbiddenError);

        Result member = await CancelRequestAsync(pending.Id, data.SquadMemberA1.Id);
        AssertFailure(member, ErrorType.ForbiddenError);

        Result expiredPendingResult = await CancelRequestAsync(expiredPending.Id, data.ManagerA.Id);
        AssertFailure(expiredPendingResult, ErrorType.ConflictError);

        foreach (MatchRequest nonPending in new[] { accepted, declined, cancelled, expired })
        {
            Result result = await CancelRequestAsync(nonPending.Id, data.ManagerA.Id);
            AssertFailure(result, ErrorType.ConflictError);
        }

        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        Assert.Equal(
            MatchRequestStatus.Pending,
            (await dbContext.MatchRequests.SingleAsync(request => request.Id == pending.Id)).Status);
        Assert.Equal(
            MatchRequestStatus.Pending,
            (await dbContext.MatchRequests.SingleAsync(request => request.Id == expiredPending.Id)).Status);
        Assert.Equal(0, await dbContext.Matches.CountAsync());
    }

    [Fact]
    public async Task Accept_DoesNotDeclineExpiredOverlappingPendingRequest()
    {
        TestData data = await SeedAsync();
        DateTime startUtc = FutureStartUtc();
        DateTime expiresAtUtc = DateTime.UtcNow.AddDays(1);
        MatchRequest acceptedCandidate = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc,
            MatchRequestStatus.Pending,
            expiresAtUtc);
        MatchRequest expiredOverlap = NewRequest(
            data.TeamB.Id,
            data.TeamA.Id,
            startUtc.AddMinutes(15),
            MatchRequestStatus.Pending,
            DateTime.UtcNow.AddMinutes(-1));
        await SeedAsync(dbContext =>
            dbContext.MatchRequests.AddRange(acceptedCandidate, expiredOverlap));

        Result result = await AcceptAsync(acceptedCandidate.Id, data.ManagerB.Id);

        Assert.True(result.IsSuccess);
        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        Assert.Equal(
            MatchRequestStatus.Accepted,
            (await dbContext.MatchRequests.SingleAsync(request => request.Id == acceptedCandidate.Id)).Status);
        Assert.Equal(
            MatchRequestStatus.Pending,
            (await dbContext.MatchRequests.SingleAsync(request => request.Id == expiredOverlap.Id)).Status);
        Assert.Equal(1, await dbContext.Matches.CountAsync());
    }

    private async Task<Result> AcceptAsync(Guid requestId, Guid callerUserId)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        Dispatcher dispatcher = scope.ServiceProvider.GetRequiredService<Dispatcher>();
        return await dispatcher.DispatchAsync(
            new AcceptMatchRequestCommand(requestId, callerUserId),
            CancellationToken.None);
    }

    private async Task<Result> DeclineAsync(Guid requestId, Guid callerUserId)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        Dispatcher dispatcher = scope.ServiceProvider.GetRequiredService<Dispatcher>();
        return await dispatcher.DispatchAsync(
            new DeclineMatchRequestCommand(requestId, callerUserId),
            CancellationToken.None);
    }

    private async Task<Result> CancelRequestAsync(Guid requestId, Guid callerUserId)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        Dispatcher dispatcher = scope.ServiceProvider.GetRequiredService<Dispatcher>();
        return await dispatcher.DispatchAsync(
            new CancelMatchRequestCommand(requestId, callerUserId),
            CancellationToken.None);
    }

    private static void AssertFailure(Result result, ErrorType expected)
    {
        Assert.True(result.IsFailure);
        Assert.Equal(expected, result.Error.Code);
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

    private static DateTime FutureStartUtc()
    {
        DateTime now = DateTime.UtcNow;
        return new DateTime(now.Year, now.Month, now.Day, 18, 0, 0, DateTimeKind.Utc).AddDays(3);
    }

    private static MatchRequest NewRequest(
        Guid requestingTeamId,
        Guid opponentTeamId,
        DateTime startUtc,
        MatchRequestStatus status,
        DateTime expiresAtUtc)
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
            CreatedAtUtc = DateTime.UtcNow
        };
    }
}

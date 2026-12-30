using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using FootyConnect.Application.Common;
using FootyConnect.Application.Common.Results;
using FootyConnect.Application.MatchRequests.Create;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;
using FootyConnect.IntegrationTests.Infrastructure;
using FootyConnect.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FootyConnect.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class MatchRequestCreationTests(SqlServerFixture sqlServerFixture) : IAsyncLifetime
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
    public async Task CreateV2Endpoint_ReturnsCreatedRequestWithLocationExpiryAndLinks()
    {
        TestData data = await SeedAsync();
        await SetTeamFormatAsync(data.TeamB.Id, MatchFormat.FiveASide);
        DateTime startUtc = FutureStartUtc();
        DateTime endUtc = startUtc.AddHours(1);
        using HttpClient client = _factory.CreateClientFor(data.ManagerA.Id);

        HttpResponseMessage response = await client.PostJsonWithKeyAsync(
            "/api/v2/match-requests",
            new
            {
                requestingTeamId = data.TeamA.Id,
                opponentTeamId = data.TeamB.Id,
                proposedStartUtc = startUtc,
                proposedEndUtc = endUtc,
                matchFormat = MatchFormat.FiveASide,
                message = "Evening match"
            });

        string body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Created, $"status: {(int)response.StatusCode} {body}");

        using JsonDocument document = JsonDocument.Parse(body);
        JsonElement root = document.RootElement;
        Assert.True(root.GetProperty("isSuccess").GetBoolean());
        JsonElement value = root.GetProperty("value");
        Guid requestId = value.GetProperty("id").GetGuid();
        string location = $"/api/v2/match-requests/{requestId}";
        Assert.Equal(location, response.Headers.Location?.ToString());

        Assert.Equal(data.TeamA.Id, value.GetProperty("requestingTeam").GetProperty("id").GetGuid());
        Assert.Equal("Alpha FC", value.GetProperty("requestingTeam").GetProperty("name").GetString());
        Assert.Equal(data.TeamB.Id, value.GetProperty("opponentTeam").GetProperty("id").GetGuid());
        Assert.Equal("Bravo FC", value.GetProperty("opponentTeam").GetProperty("name").GetString());
        Assert.Equal(startUtc, value.GetProperty("proposedStartUtc").GetDateTime());
        Assert.Equal(endUtc, value.GetProperty("proposedEndUtc").GetDateTime());
        Assert.Equal((int)MatchFormat.FiveASide, value.GetProperty("matchFormat").GetInt32());
        Assert.Equal("Evening match", value.GetProperty("message").GetString());
        Assert.Equal((int)MatchRequestStatus.Pending, value.GetProperty("status").GetInt32());
        Assert.Equal(startUtc.AddHours(-24), value.GetProperty("expiresAtUtc").GetDateTime());
        Assert.Equal(JsonValueKind.Null, value.GetProperty("respondedAtUtc").ValueKind);
        Assert.False(value.TryGetProperty("match", out _));

        JsonElement links = value.GetProperty("_links");
        Assert.Equal(location, links.GetProperty("self").GetProperty("href").GetString());
        Assert.Equal("GET", links.GetProperty("self").GetProperty("method").GetString());
        Assert.Equal($"/api/v2/teams/{data.TeamA.Id}", links.GetProperty("requesting-team").GetProperty("href").GetString());
        Assert.Equal($"/api/v2/teams/{data.TeamB.Id}", links.GetProperty("opponent-team").GetProperty("href").GetString());
        Assert.Equal($"{location}/cancel", links.GetProperty("cancel").GetProperty("href").GetString());
        Assert.Equal("POST", links.GetProperty("cancel").GetProperty("method").GetString());
        Assert.False(links.TryGetProperty("accept", out _));
        Assert.False(links.TryGetProperty("decline", out _));

        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        MatchRequest stored = await dbContext.MatchRequests.SingleAsync(request => request.Id == requestId);
        Assert.Equal(MatchRequestStatus.Pending, stored.Status);
        Assert.Equal(data.ManagerA.Id, stored.RequestedByUserId);
        Assert.Equal(startUtc.AddHours(-24), stored.ExpiresAtUtc);
    }

    [Fact]
    public async Task Create_RejectsInvalidWindowTooSoonFormatMismatchAndSameTeams()
    {
        TestData data = await SeedAsync();
        DateTime validStartUtc = FutureStartUtc();
        CreateMatchRequestCommand valid = CreateCommand(data, validStartUtc, validStartUtc.AddHours(1));

        Result invalidWindow = await CreateAsync(valid with { ProposedEndUtc = validStartUtc });
        AssertValidationFailure(invalidWindow);

        Result pastStart = await CreateAsync(valid with
        {
            ProposedStartUtc = DateTime.UtcNow.AddDays(-1),
            ProposedEndUtc = DateTime.UtcNow.AddDays(-1).AddHours(1)
        });
        AssertValidationFailure(pastStart);

        Result tooSoon = await CreateAsync(CreateCommand(
            data,
            DateTime.UtcNow.AddHours(23),
            DateTime.UtcNow.AddHours(24)));
        AssertValidationFailure(tooSoon);

        Result formatMismatch = await CreateAsync(valid with { MatchFormat = MatchFormat.FiveASide });
        AssertValidationFailure(formatMismatch);

        Result sameTeam = await CreateAsync(valid with { OpponentTeamId = data.TeamA.Id });
        AssertValidationFailure(sameTeam);

        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        Assert.Equal(0, await dbContext.MatchRequests.CountAsync());
    }

    [Fact]
    public async Task Create_RejectsNonManagerAndMissingTeams()
    {
        TestData data = await SeedAsync();
        await SetTeamFormatAsync(data.TeamB.Id, MatchFormat.FiveASide);
        DateTime startUtc = FutureStartUtc();
        CreateMatchRequestCommand command = CreateCommand(data, startUtc, startUtc.AddHours(1));

        Result nonManager = await CreateAsync(command with { CallerUserId = data.ManagerB.Id });
        Assert.True(nonManager.IsFailure);
        Assert.Equal(ErrorType.ForbiddenError, nonManager.Error.Code);

        Result missingRequestingTeam = await CreateAsync(command with { RequestingTeamId = Guid.NewGuid() });
        Assert.True(missingRequestingTeam.IsFailure);
        Assert.Equal(ErrorType.NotFoundError, missingRequestingTeam.Error.Code);

        Result missingOpponentTeam = await CreateAsync(command with { OpponentTeamId = Guid.NewGuid() });
        Assert.True(missingOpponentTeam.IsFailure);
        Assert.Equal(ErrorType.NotFoundError, missingOpponentTeam.Error.Code);

        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        Assert.Equal(0, await dbContext.MatchRequests.CountAsync());
    }

    [Theory]
    [InlineData(true, MatchStatus.Scheduled)]
    [InlineData(false, MatchStatus.Confirmed)]
    public async Task Create_RejectsOverlappingMatchForEitherTeam(
        bool requestingTeamIsBusy,
        MatchStatus existingMatchStatus)
    {
        TestData data = await SeedAsync();
        await SetTeamFormatAsync(data.TeamB.Id, MatchFormat.FiveASide);
        DateTime startUtc = FutureStartUtc();
        DateTime endUtc = startUtc.AddHours(1);
        Team teamC = await SeedTeamAsync(data.ManagerB.Id, "Charlie FC");

        MatchRequest existingAccepted = NewRequest(
            requestingTeamIsBusy ? data.TeamA.Id : teamC.Id,
            requestingTeamIsBusy ? teamC.Id : data.TeamB.Id,
            startUtc,
            endUtc,
            MatchRequestStatus.Accepted,
            DateTime.UtcNow.AddDays(1));
        Match existingMatch = NewMatch(existingAccepted, startUtc, endUtc, existingMatchStatus);
        await SeedAsync(dbContext =>
        {
            dbContext.MatchRequests.Add(existingAccepted);
            dbContext.Matches.Add(existingMatch);
        });

        Result result = await CreateAsync(CreateCommand(
            data,
            startUtc.AddMinutes(30),
            endUtc.AddMinutes(30)));

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.ConflictError, result.Error.Code);

        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        Assert.Equal(1, await dbContext.MatchRequests.CountAsync());
    }

    [Fact]
    public async Task Create_RejectsDuplicatePendingRequest()
    {
        TestData data = await SeedAsync();
        await SetTeamFormatAsync(data.TeamB.Id, MatchFormat.FiveASide);
        DateTime startUtc = FutureStartUtc();
        CreateMatchRequestCommand command = CreateCommand(data, startUtc, startUtc.AddHours(1));

        Result first = await CreateAsync(command);
        Assert.True(first.IsSuccess);

        Result second = await CreateAsync(command);
        Assert.True(second.IsFailure);
        Assert.Equal(ErrorType.ConflictError, second.Error.Code);

        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        Assert.Equal(1, await dbContext.MatchRequests.CountAsync());
    }

    [Fact]
    public async Task Create_ConcurrentDuplicateSubmission_StoresOneRequestAndReturnsConflict()
    {
        TestData data = await SeedAsync();
        await SetTeamFormatAsync(data.TeamB.Id, MatchFormat.FiveASide);
        DateTime startUtc = FutureStartUtc();
        CreateMatchRequestCommand command = CreateCommand(data, startUtc, startUtc.AddHours(1));

        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<Result> first = Task.Run(async () =>
        {
            await gate.Task;
            return await CreateAsync(command);
        });
        Task<Result> second = Task.Run(async () =>
        {
            await gate.Task;
            return await CreateAsync(command);
        });

        gate.SetResult(true);
        Result[] results = await Task.WhenAll(first, second);

        Assert.Equal(1, results.Count(result => result.IsSuccess));
        Result failed = Assert.Single(results, result => result.IsFailure);
        Assert.Equal(ErrorType.ConflictError, failed.Error.Code);

        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        Assert.Equal(1, await dbContext.MatchRequests.CountAsync());
    }

    private async Task<Result> CreateAsync(CreateMatchRequestCommand command)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        Dispatcher dispatcher = scope.ServiceProvider.GetRequiredService<Dispatcher>();
        return await dispatcher.DispatchAsync(command, CancellationToken.None);
    }

    private static void AssertValidationFailure(Result result)
    {
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.ValidationError, result.Error.Code);
    }

    private static CreateMatchRequestCommand CreateCommand(
        TestData data,
        DateTime startUtc,
        DateTime endUtc)
    {
        return new CreateMatchRequestCommand(
            data.ManagerA.Id,
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc,
            endUtc,
            MatchFormat.FiveASide,
            "Request message");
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

    private async Task<Team> SeedTeamAsync(Guid managerId, string name)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        var team = new Team
        {
            Id = Guid.NewGuid(),
            ManagerId = managerId,
            Name = name,
            MatchFormat = MatchFormat.FiveASide,
            SkillLevel = SkillLevel.Intermediate,
            CreatedAtUtc = DateTime.UtcNow
        };
        dbContext.Teams.Add(team);
        await dbContext.SaveChangesAsync(CancellationToken.None);
        return team;
    }

    private static DateTime FutureStartUtc()
    {
        DateTime now = DateTime.UtcNow;
        return new DateTime(now.Year, now.Month, now.Day, 18, 0, 0, DateTimeKind.Utc).AddDays(2);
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
        MatchStatus status)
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
            CreatedAtUtc = DateTime.UtcNow
        };
    }
}

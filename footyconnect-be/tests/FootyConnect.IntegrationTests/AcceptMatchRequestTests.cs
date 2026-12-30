using FootyConnect.Application.Common;
using FootyConnect.Application.Common.Results;
using FootyConnect.Application.MatchRequests.Accept;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;
using FootyConnect.IntegrationTests.Infrastructure;
using FootyConnect.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FootyConnect.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class AcceptMatchRequestTests(SqlServerFixture sqlServerFixture) : IAsyncLifetime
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
    public async Task Accept_CreatesScheduledMatchAndDeclinesOverlappingPendingRequests()
    {
        TestData data = await SeedAsync();
        DateTime startUtc = FutureStartUtc();
        DateTime endUtc = startUtc.AddHours(1);
        DateTime expiresAtUtc = DateTime.UtcNow.AddDays(1);

        MatchRequest acceptedCandidate = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc,
            endUtc,
            MatchRequestStatus.Pending,
            expiresAtUtc);
        DateTime overlappingStartUtc = startUtc.AddMinutes(30);
        DateTime overlappingEndUtc = overlappingStartUtc.AddHours(1);
        MatchRequest overlappingPending = NewRequest(
            data.TeamB.Id,
            data.TeamA.Id,
            overlappingStartUtc,
            overlappingEndUtc,
            MatchRequestStatus.Pending,
            expiresAtUtc);
        MatchRequest nonOverlappingPending = NewRequest(
            data.TeamB.Id,
            data.TeamA.Id,
            endUtc,
            endUtc.AddHours(1),
            MatchRequestStatus.Pending,
            expiresAtUtc);
        await SeedAsync(dbContext =>
        {
            dbContext.MatchRequests.AddRange(acceptedCandidate, overlappingPending, nonOverlappingPending);
        });

        Result result = await AcceptAsync(acceptedCandidate.Id, data.ManagerB.Id);

        Assert.True(result.IsSuccess);

        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();

        MatchRequest storedAccepted =
            await dbContext.MatchRequests.SingleAsync(request => request.Id == acceptedCandidate.Id);
        Assert.Equal(MatchRequestStatus.Accepted, storedAccepted.Status);
        Assert.NotNull(storedAccepted.RespondedAtUtc);
        Assert.Equal(data.ManagerB.Id, storedAccepted.RespondedByUserId);

        MatchRequest storedOverlapping =
            await dbContext.MatchRequests.SingleAsync(request => request.Id == overlappingPending.Id);
        Assert.Equal(MatchRequestStatus.Declined, storedOverlapping.Status);

        MatchRequest storedNonOverlapping =
            await dbContext.MatchRequests.SingleAsync(request => request.Id == nonOverlappingPending.Id);
        Assert.Equal(MatchRequestStatus.Pending, storedNonOverlapping.Status);

        Match match = await dbContext.Matches.SingleAsync();
        Assert.Equal(acceptedCandidate.Id, match.MatchRequestId);
        Assert.Equal(data.TeamA.Id, match.TeamAId);
        Assert.Equal(data.TeamB.Id, match.TeamBId);
        Assert.Equal(startUtc, match.StartUtc);
        Assert.Equal(endUtc, match.EndUtc);
        Assert.Equal(MatchFormat.FiveASide, match.MatchFormat);
        Assert.Equal(MatchStatus.Scheduled, match.Status);
    }

    [Fact]
    public async Task Accept_RejectsNonOpponentManager()
    {
        TestData data = await SeedAsync();
        DateTime startUtc = FutureStartUtc();
        MatchRequest pending = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc,
            startUtc.AddHours(1),
            MatchRequestStatus.Pending,
            DateTime.UtcNow.AddDays(1));
        await SeedAsync(dbContext => dbContext.MatchRequests.Add(pending));

        Result result = await AcceptAsync(pending.Id, data.ManagerA.Id);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.ForbiddenError, result.Error.Code);
        await AssertRequestUntouchedAsync(pending.Id, MatchRequestStatus.Pending);
    }

    [Fact]
    public async Task Accept_RejectsExpiredPendingRequest()
    {
        TestData data = await SeedAsync();
        DateTime startUtc = FutureStartUtc();
        MatchRequest expiredPending = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc,
            startUtc.AddHours(1),
            MatchRequestStatus.Pending,
            DateTime.UtcNow.AddMinutes(-1));
        await SeedAsync(dbContext => dbContext.MatchRequests.Add(expiredPending));

        Result result = await AcceptAsync(expiredPending.Id, data.ManagerB.Id);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.ConflictError, result.Error.Code);
        await AssertRequestUntouchedAsync(expiredPending.Id, MatchRequestStatus.Pending);
    }

    [Theory]
    [InlineData(MatchRequestStatus.Accepted)]
    [InlineData(MatchRequestStatus.Declined)]
    [InlineData(MatchRequestStatus.Expired)]
    [InlineData(MatchRequestStatus.Cancelled)]
    public async Task Accept_RejectsNonPendingRequest(MatchRequestStatus status)
    {
        TestData data = await SeedAsync();
        DateTime startUtc = FutureStartUtc();
        MatchRequest nonPending = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc,
            startUtc.AddHours(1),
            status,
            DateTime.UtcNow.AddDays(1));
        await SeedAsync(dbContext => dbContext.MatchRequests.Add(nonPending));

        Result result = await AcceptAsync(nonPending.Id, data.ManagerB.Id);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.ConflictError, result.Error.Code);
        await AssertRequestUntouchedAsync(nonPending.Id, status);
    }

    [Theory]
    [InlineData(true, MatchStatus.Scheduled)]
    [InlineData(false, MatchStatus.Confirmed)]
    public async Task Accept_RejectsWhenEitherTeamHasOverlappingMatch(
        bool requestingTeamIsBusy,
        MatchStatus existingMatchStatus)
    {
        TestData data = await SeedAsync();
        DateTime startUtc = FutureStartUtc();
        DateTime endUtc = startUtc.AddHours(1);
        Team teamC = await SeedTeamAsync(data.ManagerB.Id, "Charlie FC");
        DateTime expiresAtUtc = DateTime.UtcNow.AddDays(1);

        MatchRequest existingAccepted = NewRequest(
            requestingTeamIsBusy ? data.TeamA.Id : teamC.Id,
            requestingTeamIsBusy ? teamC.Id : data.TeamB.Id,
            startUtc,
            endUtc,
            MatchRequestStatus.Accepted,
            expiresAtUtc);
        Match existingMatch = NewMatch(existingAccepted, startUtc, endUtc, existingMatchStatus);
        MatchRequest pending = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc.AddMinutes(15),
            endUtc.AddMinutes(15),
            MatchRequestStatus.Pending,
            expiresAtUtc);
        await SeedAsync(dbContext =>
        {
            dbContext.MatchRequests.AddRange(existingAccepted, pending);
            dbContext.Matches.Add(existingMatch);
        });

        Result result = await AcceptAsync(pending.Id, data.ManagerB.Id);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.ConflictError, result.Error.Code);
        await AssertRequestUntouchedAsync(pending.Id, MatchRequestStatus.Pending, expectedMatchCount: 1);
    }

    [Fact]
    public async Task Accept_ConcurrentAcceptsOfSameRequest_CreateOneMatch()
    {
        TestData data = await SeedAsync();
        DateTime startUtc = FutureStartUtc();
        MatchRequest pending = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc,
            startUtc.AddHours(1),
            MatchRequestStatus.Pending,
            DateTime.UtcNow.AddDays(1));
        await SeedAsync(dbContext => dbContext.MatchRequests.Add(pending));

        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<Result> first = Task.Run(async () =>
        {
            await gate.Task;
            return await AcceptAsync(pending.Id, data.ManagerB.Id);
        });
        Task<Result> second = Task.Run(async () =>
        {
            await gate.Task;
            return await AcceptAsync(pending.Id, data.ManagerB.Id);
        });

        gate.SetResult(true);
        Result[] results = await Task.WhenAll(first, second);

        Assert.Equal(1, results.Count(result => result.IsSuccess));
        Result failed = Assert.Single(results, result => result.IsFailure);
        Assert.Equal(ErrorType.ConflictError, failed.Error.Code);

        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        Assert.Equal(1, await dbContext.Matches.CountAsync());
        MatchRequest stored = await dbContext.MatchRequests.SingleAsync(request => request.Id == pending.Id);
        Assert.Equal(MatchRequestStatus.Accepted, stored.Status);
    }

    [Fact]
    public async Task Accept_ConcurrentOverlappingRequests_CreateOneMatchAndDeclineOther()
    {
        TestData data = await SeedAsync();
        DateTime startUtc = FutureStartUtc();
        DateTime endUtc = startUtc.AddHours(1);
        DateTime expiresAtUtc = DateTime.UtcNow.AddDays(1);

        MatchRequest firstRequest = NewRequest(
            data.TeamA.Id,
            data.TeamB.Id,
            startUtc,
            endUtc,
            MatchRequestStatus.Pending,
            expiresAtUtc);
        MatchRequest secondRequest = NewRequest(
            data.TeamB.Id,
            data.TeamA.Id,
            startUtc.AddMinutes(30),
            endUtc.AddMinutes(30),
            MatchRequestStatus.Pending,
            expiresAtUtc);
        await SeedAsync(dbContext => dbContext.MatchRequests.AddRange(firstRequest, secondRequest));

        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<Result> first = Task.Run(async () =>
        {
            await gate.Task;
            return await AcceptAsync(firstRequest.Id, data.ManagerB.Id);
        });
        Task<Result> second = Task.Run(async () =>
        {
            await gate.Task;
            return await AcceptAsync(secondRequest.Id, data.ManagerA.Id);
        });

        gate.SetResult(true);
        Result[] results = await Task.WhenAll(first, second);

        Assert.Equal(1, results.Count(result => result.IsSuccess));
        Result failed = Assert.Single(results, result => result.IsFailure);
        Assert.Equal(ErrorType.ConflictError, failed.Error.Code);

        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        Match match = await dbContext.Matches.SingleAsync();
        MatchRequest accepted =
            await dbContext.MatchRequests.SingleAsync(request => request.Id == match.MatchRequestId);
        MatchRequest declined = await dbContext.MatchRequests.SingleAsync(
            request => request.Id != match.MatchRequestId);
        Assert.Equal(MatchRequestStatus.Accepted, accepted.Status);
        Assert.Equal(MatchRequestStatus.Declined, declined.Status);
    }

    private async Task<Result> AcceptAsync(Guid requestId, Guid callerUserId)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        Dispatcher dispatcher = scope.ServiceProvider.GetRequiredService<Dispatcher>();
        return await dispatcher.DispatchAsync(
            new AcceptMatchRequestCommand(requestId, callerUserId),
            CancellationToken.None);
    }

    private async Task AssertRequestUntouchedAsync(
        Guid requestId,
        MatchRequestStatus expectedStatus,
        int expectedMatchCount = 0)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        MatchRequest stored = await dbContext.MatchRequests.SingleAsync(request => request.Id == requestId);
        Assert.Equal(expectedStatus, stored.Status);
        Assert.Equal(expectedMatchCount, await dbContext.Matches.CountAsync());
        Assert.False(await dbContext.Matches.AnyAsync(match => match.MatchRequestId == requestId));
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

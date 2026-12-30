using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;
using FootyConnect.Domain.Repositories;
using FootyConnect.IntegrationTests.Infrastructure;
using FootyConnect.Persistence;
using FootyConnect.Persistence.Queries;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Reflection;

namespace FootyConnect.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class PersistenceTests(SqlServerFixture sqlServerFixture) : IAsyncLifetime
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
    public void AddPersistence_ConfiguresRetryingExecutionStrategyAndDefaultQuerySplitting()
    {
        var services = new ServiceCollection();
        services.AddPersistence(
            "Server=localhost;Database=FootyConnectOptionsTest;User Id=sa;Password=NotUsed!2026;TrustServerCertificate=True;");

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();

        Assert.True(dbContext.Database.CreateExecutionStrategy().RetriesOnFailure);

        IDbContextOptions dbOptions = dbContext.GetService<IDbContextOptions>();
        IDbContextOptionsExtension sqlExtension = dbOptions.Extensions.Single(e => e.GetType().Name == "SqlServerOptionsExtension");
        PropertyInfo? splittingProperty = sqlExtension.GetType().GetProperty("QuerySplittingBehavior");
        Assert.True(splittingProperty is not null, "Missing QuerySplittingBehavior property.");
        Assert.Equal(QuerySplittingBehavior.SingleQuery, splittingProperty.GetValue(sqlExtension));
    }

    [Fact]
    public async Task UnitOfWork_ExecuteInTransactionAsync_CommitsAndRollsBackWithExecutionStrategy()
    {
        string committedName = "Committed Pitch";
        string rolledBackName = "Rolled Back Pitch";

        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            IUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            IRepository<FootballPitch, Guid> repository =
                scope.ServiceProvider.GetRequiredService<IRepository<FootballPitch, Guid>>();
            FootyConnectDbContext dbContext =
                scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();

            async Task<bool> CommitOperation(CancellationToken cancellationToken)
            {
                await repository.AddAsync(
                    new FootballPitch { Id = Guid.NewGuid(), Name = committedName },
                    cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return true;
            }

            async Task<bool> RollbackOperation(CancellationToken cancellationToken)
            {
                await repository.AddAsync(
                    new FootballPitch { Id = Guid.NewGuid(), Name = rolledBackName },
                    cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                throw new InvalidOperationException("Simulated failure.");
            }

            bool committed = await unitOfWork.ExecuteInTransactionAsync(
                CommitOperation,
                System.Data.IsolationLevel.Serializable);

            Assert.True(committed);
            Assert.Null(dbContext.Database.CurrentTransaction);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                unitOfWork.ExecuteInTransactionAsync(
                    RollbackOperation,
                    System.Data.IsolationLevel.Serializable));

            Assert.Null(dbContext.Database.CurrentTransaction);
        }

        using IServiceScope verifyScope = _factory.Services.CreateScope();
        FootyConnectDbContext verifyContext =
            verifyScope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        Assert.True(await verifyContext.FootballPitches.AnyAsync(pitch => pitch.Name == committedName));
        Assert.False(await verifyContext.FootballPitches.AnyAsync(pitch => pitch.Name == rolledBackName));
    }

    [Fact]
    public async Task GenericRepositoryExtensions_ExecuteReadOperations()
    {
        TestData data = await SeedAsync();

        using IServiceScope scope = _factory.Services.CreateScope();
        IRepository<Team, Guid> repository = scope.ServiceProvider.GetRequiredService<IRepository<Team, Guid>>();

        Team? byId = await repository.GetByIdAsync(data.TeamA.Id);
        Assert.NotNull(byId);
        Assert.Equal(data.TeamA.Name, byId.Name);
        Assert.Null(await repository.GetByIdAsync(Guid.NewGuid()));

        Assert.True(await repository.AnyAsync(team => team.Name == "Alpha FC"));
        Assert.False(await repository.AnyAsync(team => team.Name == "Missing FC"));

        Team? first = await repository.FirstOrDefaultAsync(team => team.ManagerId == data.ManagerB.Id);
        Assert.NotNull(first);
        Assert.Equal(data.TeamB.Id, first.Id);
        Assert.Null(await repository.FirstOrDefaultAsync(team => team.Name == "Missing FC"));

        Assert.Equal(1, await repository.CountAsync(team => team.ManagerId == data.ManagerA.Id));
        Assert.Equal(2, await repository.CountAsync(_ => true));
    }

    [Fact]
    public async Task CompiledTeamAndRequestLookups_MatchEquivalentLinq()
    {
        TestData data = await SeedAsync();
        DateTime startUtc = new(2026, 12, 22, 18, 0, 0, DateTimeKind.Utc);
        MatchRequest request = CreateRequest(data, startUtc, startUtc.AddHours(1), MatchRequestStatus.Accepted);

        using (IServiceScope seedScope = _factory.Services.CreateScope())
        {
            FootyConnectDbContext seedContext =
                seedScope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
            seedContext.MatchRequests.Add(request);
            await seedContext.SaveChangesAsync(CancellationToken.None);
        }

        Guid missingId = Guid.NewGuid();

        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            FootyConnectDbContext dbContext =
                scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();

            Team? compiledTeam = await CompiledQueries.TeamById(dbContext, data.TeamA.Id);
            Team? linqTeam = await dbContext.Teams.FirstOrDefaultAsync(team => team.Id == data.TeamA.Id);
            Assert.NotNull(compiledTeam);
            Assert.NotNull(linqTeam);
            Assert.Equal(linqTeam.Id, compiledTeam.Id);
            Assert.Equal(linqTeam.Name, compiledTeam.Name);
            Assert.Null(await CompiledQueries.TeamById(dbContext, missingId));

            MatchRequest? compiledRequest = await CompiledQueries.MatchRequestById(dbContext, request.Id);
            MatchRequest? linqRequest =
                await dbContext.MatchRequests.FirstOrDefaultAsync(candidate => candidate.Id == request.Id);
            Assert.NotNull(compiledRequest);
            Assert.NotNull(linqRequest);
            Assert.Equal(linqRequest.Id, compiledRequest.Id);
            Assert.Equal(linqRequest.Status, compiledRequest.Status);
            Assert.Null(await CompiledQueries.MatchRequestById(dbContext, missingId));
        }

        using (IServiceScope repositoryScope = _factory.Services.CreateScope())
        {
            ITeamRepository teamRepository = repositoryScope.ServiceProvider.GetRequiredService<ITeamRepository>();
            IMatchRequestRepository requestRepository =
                repositoryScope.ServiceProvider.GetRequiredService<IMatchRequestRepository>();

            Team? team = await teamRepository.GetByIdAsync(data.TeamA.Id);
            Assert.NotNull(team);
            Assert.Equal(data.TeamA.Id, team.Id);

            MatchRequest? storedRequest = await requestRepository.GetByIdAsync(request.Id);
            Assert.NotNull(storedRequest);
            Assert.Equal(request.Id, storedRequest.Id);
        }
    }

    [Fact]
    public async Task CompiledOverlappingMatchLookup_MatchesEquivalentLinq()
    {
        TestData data = await SeedAsync();
        DateTime baseStartUtc = new(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc);

        MatchRequest scheduledRequest =
            CreateRequest(data, baseStartUtc, baseStartUtc.AddHours(1), MatchRequestStatus.Accepted);
        MatchRequest cancelledRequest =
            CreateRequest(data, baseStartUtc.AddHours(2), baseStartUtc.AddHours(3), MatchRequestStatus.Cancelled);
        MatchRequest confirmedRequest =
            CreateRequest(data, baseStartUtc.AddHours(4), baseStartUtc.AddHours(5), MatchRequestStatus.Accepted);
        MatchRequest completedRequest =
            CreateRequest(data, baseStartUtc.AddHours(6), baseStartUtc.AddHours(7), MatchRequestStatus.Accepted);

        using (IServiceScope seedScope = _factory.Services.CreateScope())
        {
            FootyConnectDbContext seedContext =
                seedScope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
            seedContext.MatchRequests.AddRange(
                scheduledRequest,
                cancelledRequest,
                confirmedRequest,
                completedRequest);
            seedContext.Matches.AddRange(
                CreateMatch(scheduledRequest, baseStartUtc, baseStartUtc.AddHours(1), MatchStatus.Scheduled),
                CreateMatch(cancelledRequest, baseStartUtc.AddHours(2), baseStartUtc.AddHours(3), MatchStatus.Cancelled),
                CreateMatch(confirmedRequest, baseStartUtc.AddHours(4), baseStartUtc.AddHours(5), MatchStatus.Confirmed),
                CreateMatch(completedRequest, baseStartUtc.AddHours(6), baseStartUtc.AddHours(7), MatchStatus.Completed));
            await seedContext.SaveChangesAsync(CancellationToken.None);
        }

        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        IMatchRepository matchRepository = scope.ServiceProvider.GetRequiredService<IMatchRepository>();

        await AssertOverlapMatchesLinq(
            dbContext,
            data.TeamA.Id,
            baseStartUtc.AddMinutes(30),
            baseStartUtc.AddMinutes(90),
            expected: true);
        await AssertOverlapMatchesLinq(
            dbContext,
            data.TeamB.Id,
            baseStartUtc.AddMinutes(30),
            baseStartUtc.AddMinutes(90),
            expected: true);
        await AssertOverlapMatchesLinq(
            dbContext,
            data.TeamA.Id,
            baseStartUtc.AddHours(1),
            baseStartUtc.AddHours(2),
            expected: false);
        await AssertOverlapMatchesLinq(
            dbContext,
            data.TeamA.Id,
            baseStartUtc.AddHours(-1),
            baseStartUtc,
            expected: false);
        await AssertOverlapMatchesLinq(
            dbContext,
            data.TeamA.Id,
            baseStartUtc.AddHours(4).AddMinutes(10),
            baseStartUtc.AddHours(4).AddMinutes(20),
            expected: true);
        await AssertOverlapMatchesLinq(
            dbContext,
            data.TeamA.Id,
            baseStartUtc.AddHours(2).AddMinutes(10),
            baseStartUtc.AddHours(2).AddMinutes(20),
            expected: false);
        await AssertOverlapMatchesLinq(
            dbContext,
            data.TeamA.Id,
            baseStartUtc.AddHours(6).AddMinutes(10),
            baseStartUtc.AddHours(6).AddMinutes(20),
            expected: false);

        Assert.True(await matchRepository.HasOverlappingMatchAsync(
            data.TeamA.Id,
            baseStartUtc.AddMinutes(30),
            baseStartUtc.AddMinutes(90)));
        Assert.False(await matchRepository.HasOverlappingMatchAsync(
            data.TeamA.Id,
            baseStartUtc.AddHours(1),
            baseStartUtc.AddHours(2)));
    }

    [Fact]
    public async Task MatchRepository_GetDetailAsync_LoadsGraphWithSplitQueries()
    {
        TestData data = await SeedAsync();
        DateTime startUtc = new(2026, 12, 22, 18, 0, 0, DateTimeKind.Utc);
        MatchRequest request = CreateRequest(data, startUtc, startUtc.AddHours(1), MatchRequestStatus.Accepted);
        Match match = CreateMatch(request, startUtc, startUtc.AddHours(1), MatchStatus.Scheduled);

        using (IServiceScope seedScope = _factory.Services.CreateScope())
        {
            FootyConnectDbContext seedContext =
                seedScope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
            seedContext.MatchRequests.Add(request);
            seedContext.Matches.Add(match);
            await seedContext.SaveChangesAsync(CancellationToken.None);
        }

        List<string> logEntries = [];
        using IServiceScope scope = _factory.Services.CreateScope();
        ILoggerFactory loggerFactory = scope.ServiceProvider.GetRequiredService<ILoggerFactory>();
        using var loggerProvider = new CollectingLoggerProvider(logEntries);
        loggerFactory.AddProvider(loggerProvider);
        IMatchRepository repository = scope.ServiceProvider.GetRequiredService<IMatchRepository>();

        Match? detail = await repository.GetDetailAsync(match.Id);

        Assert.NotNull(detail);
        Assert.Equal(data.TeamA.Id, detail.TeamA.Id);
        Assert.Equal(data.TeamA.Name, detail.TeamA.Name);
        Assert.Equal(data.TeamB.Id, detail.TeamB.Id);
        Assert.Equal(data.TeamB.Name, detail.TeamB.Name);
        Assert.Equal(request.Id, detail.MatchRequest.Id);

        int commandCount = logEntries.Count(entry => entry.Contains("Executed DbCommand", StringComparison.Ordinal));
        Assert.True(commandCount >= 4, $"Expected split queries but observed {commandCount} command(s).");
    }

    private async Task<TestData> SeedAsync()
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        return await TestData.SeedAsync(dbContext);
    }

    private static async Task AssertOverlapMatchesLinq(
        FootyConnectDbContext dbContext,
        Guid teamId,
        DateTime startUtc,
        DateTime endUtc,
        bool expected)
    {
        bool compiled = await CompiledQueries.HasOverlappingMatch(dbContext, teamId, startUtc, endUtc);
        bool linq = await dbContext.Matches.AnyAsync(match =>
            (match.TeamAId == teamId || match.TeamBId == teamId)
            && (match.Status == MatchStatus.Scheduled || match.Status == MatchStatus.Confirmed)
            && match.StartUtc < endUtc
            && match.EndUtc > startUtc);

        Assert.Equal(expected, compiled);
        Assert.Equal(linq, compiled);
    }

    private static MatchRequest CreateRequest(
        TestData data,
        DateTime startUtc,
        DateTime endUtc,
        MatchRequestStatus status)
    {
        return new MatchRequest
        {
            Id = Guid.NewGuid(),
            RequestingTeamId = data.TeamA.Id,
            OpponentTeamId = data.TeamB.Id,
            ProposedStartUtc = startUtc,
            ProposedEndUtc = endUtc,
            MatchFormat = MatchFormat.FiveASide,
            Status = status,
            ExpiresAtUtc = startUtc.AddHours(-24),
            RequestedByUserId = data.ManagerA.Id,
            RespondedByUserId = data.ManagerB.Id,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    private static Match CreateMatch(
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

    private sealed class CollectingLoggerProvider(List<string> entries) : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => new CollectingLogger(entries);

        public void Dispose()
        {
        }

        private sealed class CollectingLogger(List<string> entries) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                if (!IsEnabled(logLevel))
                {
                    return;
                }

                string message = formatter(state, exception);
                if (message.Contains("Executed DbCommand", StringComparison.Ordinal))
                {
                    entries.Add(message);
                }
            }
        }
    }
}

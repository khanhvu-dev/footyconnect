using FootyConnect.Application.Abstractions;
using FootyConnect.Application.Abstractions.Queries;
using FootyConnect.Application.Common;
using FootyConnect.Application.Common.Results;
using FootyConnect.Application.Discovery.DTOs;
using FootyConnect.Application.Discovery.GetDiscoveryFeed;
using FootyConnect.Application.MatchRequests.Create;
using FootyConnect.Application.MatchRequests.DTOs;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;
using FootyConnect.Domain.Repositories;
using FootyConnect.IntegrationTests.Infrastructure;
using FootyConnect.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FootyConnect.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class DiscoveryTests(SqlServerFixture sqlServerFixture) : IAsyncLifetime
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
    public async Task Discovery_ExcludesCallerTeamsAndSupportsTeamContext()
    {
        TestData data = await SeedAsync();
        Team teamA2 = await SeedTeamAsync(data.ManagerA.Id, "Charlie FC", MatchFormat.ElevenASide, SkillLevel.Beginner);

        Result<PagedResult<DiscoveryTeamDto>> managedResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(data.ManagerA.Id));

        Assert.True(managedResult.IsSuccess);
        DiscoveryTeamDto managedItem = Assert.Single(managedResult.Value.Items);
        Assert.Equal(data.TeamB.Id, managedItem.Id);
        Assert.Equal("Bravo FC", managedItem.Name);
        Assert.Equal("Manager B", managedItem.ManagerName);
        Assert.Equal(MatchFormat.SevenASide, managedItem.MatchFormat);
        Assert.Equal(SkillLevel.Advanced, managedItem.SkillLevel);
        Assert.Equal(2, managedItem.MemberCount);
        Assert.Null(managedItem.IsBusy);

        Result<PagedResult<DiscoveryTeamDto>> teamContextResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(data.ManagerA.Id, TeamId: data.TeamA.Id));

        Assert.True(teamContextResult.IsSuccess);
        Assert.Equal(2, teamContextResult.Value.Total);
        Assert.Equal(
            new[] { "Bravo FC", "Charlie FC" },
            teamContextResult.Value.Items.Select(item => item.Name).ToArray());
        Assert.DoesNotContain(teamContextResult.Value.Items, item => item.Id == data.TeamA.Id);
        Assert.Contains(teamContextResult.Value.Items, item => item.Id == teamA2.Id);

        Result<PagedResult<DiscoveryTeamDto>> memberResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(data.SquadMemberA1.Id));

        Assert.True(memberResult.IsSuccess);
        Assert.Equal(3, memberResult.Value.Total);
        Assert.Contains(memberResult.Value.Items, item => item.Id == data.TeamA.Id);

        Result<PagedResult<DiscoveryTeamDto>> memberContextResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(data.SquadMemberA1.Id, TeamId: data.TeamB.Id));

        Assert.True(memberContextResult.IsSuccess);
        Assert.Equal(2, memberContextResult.Value.Total);
        Assert.DoesNotContain(memberContextResult.Value.Items, item => item.Id == data.TeamB.Id);
    }

    [Fact]
    public async Task Discovery_FiltersByPartialNameCaseInsensitivelyAndEscapesSqlMetacharacters()
    {
        TestData data = await SeedAsync();
        await SeedTeamAsync(data.ManagerB.Id, "Gamma 100% [_] FC", MatchFormat.FiveASide, SkillLevel.Advanced);
        await SeedTeamAsync(data.ManagerB.Id, "gamma lower", MatchFormat.SevenASide, SkillLevel.Beginner);
        await SeedTeamAsync(data.ManagerB.Id, "Delta FC", MatchFormat.ElevenASide, SkillLevel.Intermediate);

        Guid callerId = data.SquadMemberA1.Id;

        Result<PagedResult<DiscoveryTeamDto>> partialResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(callerId, Name: "ALP"));
        Assert.True(partialResult.IsSuccess);
        DiscoveryTeamDto alpha = Assert.Single(partialResult.Value.Items);
        Assert.Equal(data.TeamA.Id, alpha.Id);

        Result<PagedResult<DiscoveryTeamDto>> caseInsensitiveResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(callerId, Name: "gamma"));
        Assert.True(caseInsensitiveResult.IsSuccess);
        Assert.Equal(2, caseInsensitiveResult.Value.Total);
        Assert.Equal(2, caseInsensitiveResult.Value.Items.Count);
        Assert.Contains(caseInsensitiveResult.Value.Items, item => item.Name == "Gamma 100% [_] FC");
        Assert.Contains(caseInsensitiveResult.Value.Items, item => item.Name == "gamma lower");

        Result<PagedResult<DiscoveryTeamDto>> percentResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(callerId, Name: "%"));
        Assert.True(percentResult.IsSuccess);
        Assert.Equal("Gamma 100% [_] FC", Assert.Single(percentResult.Value.Items).Name);

        Result<PagedResult<DiscoveryTeamDto>> underscoreResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(callerId, Name: "_"));
        Assert.True(underscoreResult.IsSuccess);
        Assert.Equal("Gamma 100% [_] FC", Assert.Single(underscoreResult.Value.Items).Name);

        Result<PagedResult<DiscoveryTeamDto>> bracketResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(callerId, Name: "["));
        Assert.True(bracketResult.IsSuccess);
        Assert.Equal("Gamma 100% [_] FC", Assert.Single(bracketResult.Value.Items).Name);

        Result<PagedResult<DiscoveryTeamDto>> hostileResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(callerId, Name: "' OR 1=1 --"));
        Assert.True(hostileResult.IsSuccess);
        Assert.Empty(hostileResult.Value.Items);
        Assert.Equal(0, hostileResult.Value.Total);

        Result<PagedResult<DiscoveryTeamDto>> skillResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(callerId, SkillLevel: SkillLevel.Advanced));
        Assert.True(skillResult.IsSuccess);
        Assert.Equal(2, skillResult.Value.Total);
        Assert.All(skillResult.Value.Items, item => Assert.Equal(SkillLevel.Advanced, item.SkillLevel));

        Result<PagedResult<DiscoveryTeamDto>> formatResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(callerId, MatchFormat: MatchFormat.ElevenASide));
        Assert.True(formatResult.IsSuccess);
        Assert.Equal("Delta FC", Assert.Single(formatResult.Value.Items).Name);

        Result<PagedResult<DiscoveryTeamDto>> combinedResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(
                callerId,
                Name: "gamma",
                SkillLevel: SkillLevel.Advanced,
                MatchFormat: MatchFormat.FiveASide));
        Assert.True(combinedResult.IsSuccess);
        Assert.Equal("Gamma 100% [_] FC", Assert.Single(combinedResult.Value.Items).Name);
    }

    [Fact]
    public async Task Discovery_ComputesBusyStateFromScheduledOrConfirmedOverlapsOnly()
    {
        TestData data = await SeedAsync();
        DateTime matchStartUtc = new(2026, 1, 10, 18, 0, 0, DateTimeKind.Utc);
        DateTime matchEndUtc = matchStartUtc.AddHours(1);

        Team teamC = await SeedTeamAsync(data.ManagerB.Id, "Charlie FC", MatchFormat.FiveASide, SkillLevel.Beginner);
        Team teamD = await SeedTeamAsync(data.ManagerB.Id, "Delta FC", MatchFormat.SevenASide, SkillLevel.Intermediate);
        Team teamE = await SeedTeamAsync(data.ManagerB.Id, "Echo FC", MatchFormat.ElevenASide, SkillLevel.Advanced);

        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            FootyConnectDbContext dbContext =
                scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();

            MatchRequest scheduledRequest = NewRequest(
                data.TeamA.Id,
                data.TeamB.Id,
                matchStartUtc,
                matchEndUtc,
                MatchRequestStatus.Accepted);
            MatchRequest cancelledRequest = NewRequest(
                teamC.Id,
                data.TeamA.Id,
                matchStartUtc,
                matchEndUtc,
                MatchRequestStatus.Cancelled);
            MatchRequest confirmedRequest = NewRequest(
                teamD.Id,
                data.TeamA.Id,
                matchStartUtc,
                matchEndUtc,
                MatchRequestStatus.Accepted);
            MatchRequest completedRequest = NewRequest(
                teamE.Id,
                data.TeamA.Id,
                matchStartUtc,
                matchEndUtc,
                MatchRequestStatus.Accepted);
            MatchRequest pendingRequest = NewRequest(
                teamC.Id,
                data.TeamA.Id,
                matchStartUtc.AddMinutes(30),
                matchEndUtc.AddMinutes(30),
                MatchRequestStatus.Pending);

            User activeMember = NewUser("Active Member", "active-member@footyconnect.test");
            User inactiveMember = NewUser("Inactive Member", "inactive-member@footyconnect.test");

            dbContext.Users.AddRange(activeMember, inactiveMember);
            dbContext.MatchRequests.AddRange(
                scheduledRequest,
                cancelledRequest,
                confirmedRequest,
                completedRequest,
                pendingRequest);
            dbContext.Matches.AddRange(
                NewMatch(scheduledRequest, matchStartUtc, matchEndUtc, MatchStatus.Scheduled),
                NewMatch(cancelledRequest, matchStartUtc, matchEndUtc, MatchStatus.Cancelled),
                NewMatch(confirmedRequest, matchStartUtc, matchEndUtc, MatchStatus.Confirmed),
                NewMatch(completedRequest, matchStartUtc, matchEndUtc, MatchStatus.Completed));
            dbContext.TeamMembers.AddRange(
                NewMembership(data.TeamA.Id, activeMember.Id, isActive: true),
                NewMembership(data.TeamA.Id, inactiveMember.Id, isActive: false));
            await dbContext.SaveChangesAsync(CancellationToken.None);
        }

        Guid callerId = data.SquadMemberA1.Id;

        Result<PagedResult<DiscoveryTeamDto>> noWindowResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(callerId));
        Assert.True(noWindowResult.IsSuccess);
        Assert.All(noWindowResult.Value.Items, item => Assert.Null(item.IsBusy));
        Assert.Equal(3, noWindowResult.Value.Items.Single(item => item.Id == data.TeamA.Id).MemberCount);

        DateTime busyFromUtc = matchStartUtc.AddMinutes(15);
        DateTime busyToUtc = matchStartUtc.AddMinutes(45);
        Result<PagedResult<DiscoveryTeamDto>> busyResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(callerId, BusyFromUtc: busyFromUtc, BusyToUtc: busyToUtc));

        Assert.True(busyResult.IsSuccess);
        Assert.Equal(5, busyResult.Value.Total);
        Dictionary<Guid, bool?> busyById = busyResult.Value.Items.ToDictionary(item => item.Id, item => item.IsBusy);
        Assert.True(busyById[data.TeamA.Id]);
        Assert.True(busyById[data.TeamB.Id]);
        Assert.True(busyById[teamD.Id]);
        Assert.False(busyById[teamC.Id]);
        Assert.False(busyById[teamE.Id]);

        Result<PagedResult<DiscoveryTeamDto>> endingAtStartResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(
                callerId,
                Name: "Alpha",
                BusyFromUtc: matchStartUtc.AddHours(-1),
                BusyToUtc: matchStartUtc));
        Assert.True(endingAtStartResult.IsSuccess);
        Assert.False(Assert.Single(endingAtStartResult.Value.Items).IsBusy);

        Result<PagedResult<DiscoveryTeamDto>> startingAtEndResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(
                callerId,
                Name: "Alpha",
                BusyFromUtc: matchEndUtc,
                BusyToUtc: matchEndUtc.AddHours(1)));
        Assert.True(startingAtEndResult.IsSuccess);
        Assert.False(Assert.Single(startingAtEndResult.Value.Items).IsBusy);

        Result<PagedResult<DiscoveryTeamDto>> oneSidedFromResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(callerId, BusyFromUtc: busyFromUtc));
        Assert.True(oneSidedFromResult.IsFailure);
        Assert.Equal(ErrorType.ValidationError, oneSidedFromResult.Error.Code);

        Result<PagedResult<DiscoveryTeamDto>> oneSidedToResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(callerId, BusyToUtc: busyToUtc));
        Assert.True(oneSidedToResult.IsFailure);
        Assert.Equal(ErrorType.ValidationError, oneSidedToResult.Error.Code);

        Result<PagedResult<DiscoveryTeamDto>> reversedWindowResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(callerId, BusyFromUtc: busyToUtc, BusyToUtc: busyFromUtc));
        Assert.True(reversedWindowResult.IsFailure);
        Assert.Equal(ErrorType.ValidationError, reversedWindowResult.Error.Code);
    }

    [Fact]
    public async Task Discovery_DefaultsToTwentyTeamsOrdersByNameAndRejectsOversizedPages()
    {
        TestData data = await SeedAsync();
        await SeedManyTeamsAsync(data.ManagerB.Id, count: 53);

        Guid callerId = data.SquadMemberA1.Id;

        Result<PagedResult<DiscoveryTeamDto>> defaultResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(callerId));
        Assert.True(defaultResult.IsSuccess);
        Assert.Equal(55, defaultResult.Value.Total);
        Assert.Equal(1, defaultResult.Value.Page);
        Assert.Equal(20, defaultResult.Value.PageSize);
        Assert.Equal(20, defaultResult.Value.Items.Count);
        Assert.Equal(
            new[] { "Alpha FC", "Bravo FC" },
            defaultResult.Value.Items.Take(2).Select(item => item.Name).ToArray());
        string[] defaultNames = defaultResult.Value.Items.Select(item => item.Name).ToArray();
        Assert.Equal(defaultNames.OrderBy(name => name, StringComparer.Ordinal).ToArray(), defaultNames);

        Result<PagedResult<DiscoveryTeamDto>> pageTwoResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(callerId, Page: 2, PageSize: 20));
        Assert.True(pageTwoResult.IsSuccess);
        Assert.Equal(2, pageTwoResult.Value.Page);
        Assert.Equal(20, pageTwoResult.Value.Items.Count);
        Assert.Empty(pageTwoResult.Value.Items.Select(item => item.Id)
            .Intersect(defaultResult.Value.Items.Select(item => item.Id)));

        Result<PagedResult<DiscoveryTeamDto>> pageFourResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(callerId, Page: 4, PageSize: 20));
        Assert.True(pageFourResult.IsSuccess);
        Assert.Empty(pageFourResult.Value.Items);

        Result<PagedResult<DiscoveryTeamDto>> maxPageSizeResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(callerId, PageSize: 50));
        Assert.True(maxPageSizeResult.IsSuccess);
        Assert.Equal(50, maxPageSizeResult.Value.Items.Count);
        Assert.Equal(50, maxPageSizeResult.Value.PageSize);

        Result<PagedResult<DiscoveryTeamDto>> oversizedPageResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(callerId, PageSize: 51));
        Assert.True(oversizedPageResult.IsFailure);
        Assert.Equal(ErrorType.ValidationError, oversizedPageResult.Error.Code);

        Result<PagedResult<DiscoveryTeamDto>> invalidPageResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(callerId, Page: 0));
        Assert.True(invalidPageResult.IsFailure);
        Assert.Equal(ErrorType.ValidationError, invalidPageResult.Error.Code);

        Result<PagedResult<DiscoveryTeamDto>> emptyResult = await DispatchAsync(
            new GetDiscoveryFeedQuery(callerId, Name: "No Such Team"));
        Assert.True(emptyResult.IsSuccess);
        Assert.Empty(emptyResult.Value.Items);
        Assert.Equal(0, emptyResult.Value.Total);
    }

    [Fact]
    public async Task Discovery_CacheServesRepeatedQueryUntilInvalidated()
    {
        TestData data = await SeedAsync();
        Guid callerId = data.SquadMemberA1.Id;
        var query = new GetDiscoveryFeedQuery(callerId);

        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            var handler = scope.ServiceProvider
                .GetRequiredService<IQueryHandler<GetDiscoveryFeedQuery, PagedResult<DiscoveryTeamDto>>>();
            Assert.IsType<CachedDiscoveryFeedQueryHandler>(handler);
            Assert.NotNull(_factory.Services.GetRequiredKeyedService<IDiscoveryCache>(DiscoveryCacheKeys.Feed));
        }

        Result<PagedResult<DiscoveryTeamDto>> first = await DispatchAsync(query);
        Assert.True(first.IsSuccess);
        Assert.Equal(2, first.Value.Total);

        await SeedTeamAsync(data.ManagerB.Id, "Charlie FC", MatchFormat.ElevenASide, SkillLevel.Beginner);

        Result<PagedResult<DiscoveryTeamDto>> cached = await DispatchAsync(query);
        Assert.True(cached.IsSuccess);
        Assert.Equal(2, cached.Value.Total);

        IDiscoveryCacheInvalidator invalidator =
            _factory.Services.GetRequiredService<IDiscoveryCacheInvalidator>();
        invalidator.Invalidate();

        Result<PagedResult<DiscoveryTeamDto>> refreshed = await DispatchAsync(query);
        Assert.True(refreshed.IsSuccess);
        Assert.Equal(3, refreshed.Value.Total);
    }

    [Fact]
    public async Task Discovery_CacheIsInvalidatedByMatchRequestWrite()
    {
        TestData data = await SeedAsync();
        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            FootyConnectDbContext dbContext =
                scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
            Team teamB = await dbContext.Teams.SingleAsync(team => team.Id == data.TeamB.Id);
            teamB.MatchFormat = MatchFormat.FiveASide;
            await dbContext.SaveChangesAsync(CancellationToken.None);
        }

        Guid callerId = data.SquadMemberA1.Id;
        var query = new GetDiscoveryFeedQuery(callerId);
        Result<PagedResult<DiscoveryTeamDto>> warmResult = await DispatchAsync(query);
        Assert.True(warmResult.IsSuccess);
        Assert.Equal(2, warmResult.Value.Total);

        await SeedTeamAsync(data.ManagerB.Id, "Charlie FC", MatchFormat.FiveASide, SkillLevel.Beginner);

        Result<PagedResult<DiscoveryTeamDto>> cachedResult = await DispatchAsync(query);
        Assert.True(cachedResult.IsSuccess);
        Assert.Equal(2, cachedResult.Value.Total);

        DateTime startUtc = DateTime.UtcNow.Date.AddDays(3).AddHours(18);
        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            var dispatcher = scope.ServiceProvider.GetRequiredService<Dispatcher>();
            Result<MatchRequestDto> createResult = await dispatcher.DispatchAsync(
                new CreateMatchRequestCommand(
                    data.ManagerA.Id,
                    data.TeamA.Id,
                    data.TeamB.Id,
                    startUtc,
                    startUtc.AddHours(1),
                    MatchFormat.FiveASide,
                    "Cache invalidation"),
                CancellationToken.None);
            Assert.True(createResult.IsSuccess);
        }

        Result<PagedResult<DiscoveryTeamDto>> refreshedResult = await DispatchAsync(query);
        Assert.True(refreshedResult.IsSuccess);
        Assert.Equal(3, refreshedResult.Value.Total);
    }

    [Fact]
    public async Task Discovery_ExecutesSingleParameterizedStatement()
    {
        TestData data = await SeedAsync();
        List<string> logEntries = [];
        using IServiceScope scope = _factory.Services.CreateScope();
        ILoggerFactory loggerFactory = scope.ServiceProvider.GetRequiredService<ILoggerFactory>();
        using var loggerProvider = new CollectingLoggerProvider(logEntries);
        loggerFactory.AddProvider(loggerProvider);
        IDiscoveryRepository repository = scope.ServiceProvider.GetRequiredService<IDiscoveryRepository>();

        DiscoveryPage page = await repository.GetTeamsAsync(new DiscoveryFilter(
            data.SquadMemberA1.Id,
            TeamId: null,
            Name: "' OR 1=1 --",
            SkillLevel: null,
            MatchFormat: null,
            BusyFromUtc: null,
            BusyToUtc: null,
            Page: 1,
            PageSize: 20));

        Assert.Empty(page.Items);
        Assert.Equal(0, page.Total);
        string command = Assert.Single(logEntries);
        string[] lines = command.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        string sqlText = string.Join('\n', lines.Skip(1));
        Assert.Contains("COUNT(*) OVER()", sqlText);
        Assert.Contains("ESCAPE N'\\'", sqlText);
        Assert.Matches(@"@p\d+", sqlText);
        Assert.DoesNotContain("OR 1=1", sqlText);
    }

    private async Task<Result<PagedResult<DiscoveryTeamDto>>> DispatchAsync(GetDiscoveryFeedQuery query)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<Dispatcher>();
        return await dispatcher.DispatchAsync(query);
    }

    private async Task<TestData> SeedAsync()
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        return await TestData.SeedAsync(dbContext);
    }

    private async Task<Team> SeedTeamAsync(
        Guid managerId,
        string name,
        MatchFormat matchFormat,
        SkillLevel skillLevel)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        Team team = NewTeam(managerId, name, matchFormat, skillLevel);
        dbContext.Teams.Add(team);
        await dbContext.SaveChangesAsync(CancellationToken.None);
        return team;
    }

    private async Task SeedManyTeamsAsync(Guid managerId, int count)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        for (int index = 1; index <= count; index++)
        {
            dbContext.Teams.Add(NewTeam(
                managerId,
                $"Team {index:D3}",
                MatchFormat.FiveASide,
                SkillLevel.Intermediate));
        }

        await dbContext.SaveChangesAsync(CancellationToken.None);
    }

    private static Team NewTeam(Guid managerId, string name, MatchFormat matchFormat, SkillLevel skillLevel)
    {
        return new Team
        {
            Id = Guid.NewGuid(),
            ManagerId = managerId,
            Name = name,
            MatchFormat = matchFormat,
            SkillLevel = skillLevel,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    private static User NewUser(string name, string email)
    {
        return new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            PasswordHash = "not-used-in-integration-tests",
            UserRole = UserRole.NormalUser,
            Name = name,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    private static TeamMember NewMembership(Guid teamId, Guid userId, bool isActive)
    {
        return new TeamMember
        {
            Id = Guid.NewGuid(),
            TeamId = teamId,
            UserId = userId,
            MemberRole = MemberRole.Player,
            JoinedAtUtc = DateTime.UtcNow,
            IsActive = isActive,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    private static MatchRequest NewRequest(
        Guid requestingTeamId,
        Guid opponentTeamId,
        DateTime startUtc,
        DateTime endUtc,
        MatchRequestStatus status)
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
            ExpiresAtUtc = startUtc.AddHours(-24),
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

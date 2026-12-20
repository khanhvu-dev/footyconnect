using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;
using FootyConnect.Persistence;

namespace FootyConnect.IntegrationTests.Infrastructure;

public sealed class TestData
{
    public required User ManagerA { get; init; }
    public required User ManagerB { get; init; }
    public required Team TeamA { get; init; }
    public required Team TeamB { get; init; }
    public required User SquadMemberA1 { get; init; }
    public required User SquadMemberA2 { get; init; }
    public required User SquadMemberB1 { get; init; }
    public required User SquadMemberB2 { get; init; }

    public static async Task<TestData> SeedAsync(
        FootyConnectDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        DateTime now = DateTime.UtcNow;

        User managerA = CreateUser("manager-a@footyconnect.test", "Manager A", now);
        User managerB = CreateUser("manager-b@footyconnect.test", "Manager B", now);
        User squadMemberA1 = CreateUser("squad-a1@footyconnect.test", "Squad A1", now);
        User squadMemberA2 = CreateUser("squad-a2@footyconnect.test", "Squad A2", now);
        User squadMemberB1 = CreateUser("squad-b1@footyconnect.test", "Squad B1", now);
        User squadMemberB2 = CreateUser("squad-b2@footyconnect.test", "Squad B2", now);

        dbContext.Users.AddRange(
            managerA,
            managerB,
            squadMemberA1,
            squadMemberA2,
            squadMemberB1,
            squadMemberB2);
        await dbContext.SaveChangesAsync(cancellationToken);

        var teamA = new Team
        {
            Id = Guid.NewGuid(),
            ManagerId = managerA.Id,
            Name = "Alpha FC",
            MatchFormat = MatchFormat.FiveASide,
            SkillLevel = SkillLevel.Intermediate,
            CreatedAtUtc = now
        };

        var teamB = new Team
        {
            Id = Guid.NewGuid(),
            ManagerId = managerB.Id,
            Name = "Bravo FC",
            MatchFormat = MatchFormat.SevenASide,
            SkillLevel = SkillLevel.Advanced,
            CreatedAtUtc = now
        };

        dbContext.Teams.AddRange(teamA, teamB);
        await dbContext.SaveChangesAsync(cancellationToken);

        dbContext.TeamMembers.AddRange(
            CreateMembership(teamA.Id, squadMemberA1.Id, now),
            CreateMembership(teamA.Id, squadMemberA2.Id, now),
            CreateMembership(teamB.Id, squadMemberB1.Id, now),
            CreateMembership(teamB.Id, squadMemberB2.Id, now));
        await dbContext.SaveChangesAsync(cancellationToken);

        return new TestData
        {
            ManagerA = managerA,
            ManagerB = managerB,
            TeamA = teamA,
            TeamB = teamB,
            SquadMemberA1 = squadMemberA1,
            SquadMemberA2 = squadMemberA2,
            SquadMemberB1 = squadMemberB1,
            SquadMemberB2 = squadMemberB2
        };
    }

    private static User CreateUser(string email, string name, DateTime now)
    {
        return new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            PasswordHash = "not-used-in-integration-tests",
            UserRole = UserRole.NormalUser,
            Name = name,
            CreatedAtUtc = now
        };
    }

    private static TeamMember CreateMembership(Guid teamId, Guid userId, DateTime now)
    {
        return new TeamMember
        {
            Id = Guid.NewGuid(),
            TeamId = teamId,
            UserId = userId,
            MemberRole = MemberRole.Player,
            JoinedAtUtc = now,
            IsActive = true,
            CreatedAtUtc = now
        };
    }
}

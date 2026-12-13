using FootyConnect.Domain.Enums;

namespace FootyConnect.Domain.Entities;

public class Team : Entity<Guid>
{
    public Guid ManagerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public MatchFormat MatchFormat { get; set; }
    public SkillLevel SkillLevel { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public User Manager { get; set; } = null!;
    public ICollection<TeamMember> TeamMembers { get; set; } = [];
    public ICollection<MatchRequest> OutgoingMatchRequests { get; set; } = [];
    public ICollection<MatchRequest> IncomingMatchRequests { get; set; } = [];
    public ICollection<Match> MatchesAsTeamA { get; set; } = [];
    public ICollection<Match> MatchesAsTeamB { get; set; } = [];
}

using FootyConnect.Domain.Enums;

namespace FootyConnect.Domain.Entities;

public class TeamMember : Entity<Guid>
{
    public Guid TeamId { get; set; }
    public Guid UserId { get; set; }
    public MemberRole MemberRole { get; set; } = MemberRole.Player;
    public DateTime JoinedAtUtc { get; set; }
    public DateTime? LeftAtUtc { get; set; }
    public bool IsActive { get; set; } = true;
    public Team Team { get; set; } = null!;
    public User User { get; set; } = null!;
}

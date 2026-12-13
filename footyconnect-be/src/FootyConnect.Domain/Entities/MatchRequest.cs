using FootyConnect.Domain.Enums;

namespace FootyConnect.Domain.Entities;

public class MatchRequest : Entity<Guid>
{
    public Guid RequestingTeamId { get; set; }
    public Guid OpponentTeamId { get; set; }
    public DateTime ProposedStartUtc { get; set; }
    public DateTime ProposedEndUtc { get; set; }
    public MatchFormat MatchFormat { get; set; }
    public string? Message { get; set; }
    public MatchRequestStatus Status { get; set; } = MatchRequestStatus.Pending;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RespondedAtUtc { get; set; }
    public Guid? RespondedByUserId { get; set; }
    public Guid? RequestedByUserId { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public Team RequestingTeam { get; set; } = null!;
    public Team OpponentTeam { get; set; } = null!;
    public Match? Match { get; set; }
}

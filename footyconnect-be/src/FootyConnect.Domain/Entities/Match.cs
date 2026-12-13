using FootyConnect.Domain.Enums;

namespace FootyConnect.Domain.Entities;

public class Match : Entity<Guid>
{
    public Guid MatchRequestId { get; set; }
    public Guid TeamAId { get; set; }
    public Guid TeamBId { get; set; }
    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }
    public MatchFormat MatchFormat { get; set; }
    public MatchStatus Status { get; set; } = MatchStatus.Scheduled;
    public DateTime? ConfirmedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public Guid? CancelledByUserId { get; set; }
    public string? CancellationReason { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public MatchRequest MatchRequest { get; set; } = null!;
    public Team TeamA { get; set; } = null!;
    public Team TeamB { get; set; } = null!;
}

using FootyConnect.Domain.Enums;

namespace FootyConnect.Application.MatchRequests.DTOs;

public sealed class MatchRequestSummaryDto
{
    public Guid Id { get; set; }

    public MatchRequestTeamDto RequestingTeam { get; set; } = new();

    public MatchRequestTeamDto OpponentTeam { get; set; } = new();

    public DateTime ProposedStartUtc { get; set; }

    public DateTime ProposedEndUtc { get; set; }

    public MatchFormat MatchFormat { get; set; }

    public string? Message { get; set; }

    public MatchRequestStatus Status { get; set; }

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime? RespondedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}

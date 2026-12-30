using FootyConnect.Domain.Enums;

namespace FootyConnect.Application.MatchRequests.DTOs;

public sealed class MatchSummaryDto
{
    public Guid Id { get; set; }

    public DateTime StartUtc { get; set; }

    public DateTime EndUtc { get; set; }

    public MatchFormat MatchFormat { get; set; }

    public MatchStatus Status { get; set; }
}

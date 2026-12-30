using FootyConnect.Domain.Enums;

namespace FootyConnect.WebAPI.Models.V2.MatchRequests;

public sealed class CreateMatchRequestRequest
{
    public Guid RequestingTeamId { get; set; }

    public Guid OpponentTeamId { get; set; }

    public DateTime ProposedStartUtc { get; set; }

    public DateTime ProposedEndUtc { get; set; }

    public MatchFormat MatchFormat { get; set; }

    public string? Message { get; set; }
}

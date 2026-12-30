using System.Text.Json.Serialization;
using FootyConnect.Application.Common.Links;
using FootyConnect.Domain.Enums;

namespace FootyConnect.Application.MatchRequests.DTOs;

public sealed class MatchRequestDto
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

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public MatchSummaryDto? Match { get; set; }

    [JsonPropertyName("_links")]
    public IReadOnlyDictionary<string, LinkDto> Links { get; set; } = new Dictionary<string, LinkDto>();
}

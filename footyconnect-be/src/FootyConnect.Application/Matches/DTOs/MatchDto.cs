using System.Text.Json.Serialization;
using FootyConnect.Application.Common.Links;
using FootyConnect.Application.MatchRequests.DTOs;
using FootyConnect.Domain.Enums;

namespace FootyConnect.Application.Matches.DTOs;

public sealed class MatchDto
{
    public Guid Id { get; set; }

    public MatchTeamDto TeamA { get; set; } = new();

    public MatchTeamDto TeamB { get; set; } = new();

    public DateTime StartUtc { get; set; }

    public DateTime EndUtc { get; set; }

    public MatchFormat MatchFormat { get; set; }

    public MatchStatus Status { get; set; }

    public DateTime? ConfirmedAtUtc { get; set; }

    public DateTime? CancelledAtUtc { get; set; }

    public string? CancellationReason { get; set; }

    public MatchRequestSummaryDto Request { get; set; } = new();

    [JsonPropertyName("_links")]
    public IReadOnlyDictionary<string, LinkDto> Links { get; set; } = new Dictionary<string, LinkDto>();
}

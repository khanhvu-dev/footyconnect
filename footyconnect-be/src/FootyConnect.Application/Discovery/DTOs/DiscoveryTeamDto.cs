using System.Text.Json.Serialization;
using FootyConnect.Application.Common.Links;
using FootyConnect.Domain.Enums;

namespace FootyConnect.Application.Discovery.DTOs;

public class DiscoveryTeamDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? ManagerName { get; set; }

    public MatchFormat MatchFormat { get; set; }

    public SkillLevel SkillLevel { get; set; }

    public int MemberCount { get; set; }

    public bool? IsBusy { get; set; }

    [JsonPropertyName("_links")]
    public IReadOnlyDictionary<string, LinkDto> Links { get; set; } = new Dictionary<string, LinkDto>();
}

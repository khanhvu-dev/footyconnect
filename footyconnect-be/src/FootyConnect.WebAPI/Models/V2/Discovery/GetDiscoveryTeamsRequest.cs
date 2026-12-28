using FootyConnect.Domain.Enums;

namespace FootyConnect.WebAPI.Models.V2.Discovery;

public sealed class GetDiscoveryTeamsRequest
{
    public string? Name { get; set; }

    public SkillLevel? SkillLevel { get; set; }

    public MatchFormat? MatchFormat { get; set; }

    public DateTime? BusyFromUtc { get; set; }

    public DateTime? BusyToUtc { get; set; }

    public int? Page { get; set; }

    public int? PageSize { get; set; }

    public Guid? TeamId { get; set; }
}

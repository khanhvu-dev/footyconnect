using FootyConnect.Domain.Enums;

namespace FootyConnect.Domain.Repositories;

public sealed record DiscoveryTeamRow(
    Guid Id,
    string Name,
    string? ManagerName,
    MatchFormat MatchFormat,
    SkillLevel SkillLevel,
    int MemberCount,
    bool? IsBusy);

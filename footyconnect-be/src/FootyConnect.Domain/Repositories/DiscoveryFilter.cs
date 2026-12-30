using FootyConnect.Domain.Enums;

namespace FootyConnect.Domain.Repositories;

public sealed record DiscoveryFilter(
    Guid CallerUserId,
    Guid? TeamId,
    string? Name,
    SkillLevel? SkillLevel,
    MatchFormat? MatchFormat,
    DateTime? BusyFromUtc,
    DateTime? BusyToUtc,
    int Page,
    int PageSize);

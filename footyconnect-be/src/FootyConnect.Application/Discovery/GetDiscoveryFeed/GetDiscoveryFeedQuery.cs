using FootyConnect.Application.Abstractions.Queries;
using FootyConnect.Application.Common;
using FootyConnect.Application.Discovery.DTOs;
using FootyConnect.Domain.Enums;

namespace FootyConnect.Application.Discovery.GetDiscoveryFeed;

public sealed record GetDiscoveryFeedQuery(
    Guid CallerUserId,
    string? Name = null,
    SkillLevel? SkillLevel = null,
    MatchFormat? MatchFormat = null,
    DateTime? BusyFromUtc = null,
    DateTime? BusyToUtc = null,
    int? Page = null,
    int? PageSize = null,
    Guid? TeamId = null) : IQuery<PagedResult<DiscoveryTeamDto>>;

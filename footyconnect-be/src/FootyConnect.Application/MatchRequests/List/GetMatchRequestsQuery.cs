using FootyConnect.Application.Abstractions.Queries;
using FootyConnect.Application.Common;
using FootyConnect.Application.MatchRequests.DTOs;
using FootyConnect.Domain.Enums;

namespace FootyConnect.Application.MatchRequests.List;

public sealed record GetMatchRequestsQuery(
    Guid CallerUserId,
    MatchRequestDirection? Direction = null,
    MatchRequestStatus? Status = null,
    int? Page = null,
    int? PageSize = null) : IQuery<PagedResult<MatchRequestDto>>;

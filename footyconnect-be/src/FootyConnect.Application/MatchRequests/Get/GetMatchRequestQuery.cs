using FootyConnect.Application.Abstractions.Queries;
using FootyConnect.Application.MatchRequests.DTOs;

namespace FootyConnect.Application.MatchRequests.Get;

public sealed record GetMatchRequestQuery(Guid RequestId, Guid CallerUserId) : IQuery<MatchRequestDto>;

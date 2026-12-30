using FootyConnect.Application.Abstractions.Queries;
using FootyConnect.Application.Matches.DTOs;

namespace FootyConnect.Application.Matches.Get;

public sealed record GetMatchQuery(Guid MatchId, Guid CallerUserId) : IQuery<MatchDto>;

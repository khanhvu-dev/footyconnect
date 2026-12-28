using FootyConnect.Domain.Enums;

namespace FootyConnect.Application.Common.Links;

public sealed record MatchRequestLinkContext(
    Guid RequestId,
    Guid RequestingTeamId,
    Guid OpponentTeamId,
    MatchRequestStatus Status,
    DateTime ExpiresAtUtc,
    Guid? MatchId,
    Guid CurrentUserId,
    Guid RequestingTeamManagerId,
    Guid OpponentTeamManagerId,
    DateTime NowUtc);

public sealed record MatchLinkContext(
    Guid MatchId,
    Guid TeamAId,
    Guid TeamBId,
    Guid MatchRequestId,
    MatchStatus Status,
    Guid CurrentUserId,
    Guid TeamAManagerId,
    Guid TeamBManagerId);

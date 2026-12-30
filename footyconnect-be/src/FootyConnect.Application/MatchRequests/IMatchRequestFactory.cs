using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;

namespace FootyConnect.Application.MatchRequests;

public interface IMatchRequestFactory
{
    MatchRequest Create(
        Guid requestingTeamId,
        Guid opponentTeamId,
        DateTime proposedStartUtc,
        DateTime proposedEndUtc,
        MatchFormat matchFormat,
        string? message,
        Guid requestedByUserId);
}

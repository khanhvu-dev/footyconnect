using FootyConnect.Application.Abstractions;
using FootyConnect.CrossCuttingConcerns.DateTimes;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;

namespace FootyConnect.Application.MatchRequests;

public sealed class MatchRequestFactory(
    IDateTimeProvider dateTimeProvider,
    IMatchRequestSettings settings) : IMatchRequestFactory
{
    public MatchRequest Create(
        Guid requestingTeamId,
        Guid opponentTeamId,
        DateTime proposedStartUtc,
        DateTime proposedEndUtc,
        MatchFormat matchFormat,
        string? message,
        Guid requestedByUserId)
    {
        DateTime nowUtc = dateTimeProvider.UtcNow;

        return new MatchRequest
        {
            Id = Guid.NewGuid(),
            RequestingTeamId = requestingTeamId,
            OpponentTeamId = opponentTeamId,
            ProposedStartUtc = proposedStartUtc,
            ProposedEndUtc = proposedEndUtc,
            MatchFormat = matchFormat,
            Message = message,
            Status = MatchRequestStatus.Pending,
            ExpiresAtUtc = MatchRequestExpiry.CalculateExpiresAtUtc(nowUtc, proposedStartUtc, settings),
            RequestedByUserId = requestedByUserId,
            CreatedAtUtc = nowUtc
        };
    }
}

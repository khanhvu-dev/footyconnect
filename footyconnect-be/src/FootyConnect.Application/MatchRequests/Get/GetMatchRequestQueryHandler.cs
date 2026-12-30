using FootyConnect.Application.Abstractions.Queries;
using FootyConnect.Application.Common.Links;
using FootyConnect.Application.Common.Results;
using FootyConnect.Application.MatchRequests.DTOs;
using FootyConnect.CrossCuttingConcerns.DateTimes;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;
using FootyConnect.Domain.Repositories;

namespace FootyConnect.Application.MatchRequests.Get;

public sealed class GetMatchRequestQueryHandler(
    IMatchRequestRepository matchRequestRepository,
    ITeamRepository teamRepository,
    IRepository<Match, Guid> matches,
    IDateTimeProvider dateTimeProvider,
    IResourceLinkBuilder linkBuilder)
    : IQueryHandler<GetMatchRequestQuery, MatchRequestDto>
{
    public async Task<Result<MatchRequestDto>> HandleAsync(
        GetMatchRequestQuery query,
        CancellationToken cancellationToken)
    {
        MatchRequest? request = await matchRequestRepository.GetByIdAsync(query.RequestId, cancellationToken);
        if (request is null)
        {
            return Result.Failure<MatchRequestDto>(
                new Error(ErrorType.NotFoundError, "Match request not found."));
        }

        Team? requestingTeam = await teamRepository.GetByIdAsync(request.RequestingTeamId, cancellationToken);
        Team? opponentTeam = await teamRepository.GetByIdAsync(request.OpponentTeamId, cancellationToken);
        if (requestingTeam is null || opponentTeam is null)
        {
            return Result.Failure<MatchRequestDto>(
                new Error(ErrorType.NotFoundError, "A team for this match request was not found."));
        }

        if (requestingTeam.ManagerId != query.CallerUserId && opponentTeam.ManagerId != query.CallerUserId)
        {
            return Result.Failure<MatchRequestDto>(
                new Error(ErrorType.ForbiddenError, "Only a manager of either team can view this match request."));
        }

        Match? match = null;
        if (request.Status == MatchRequestStatus.Accepted)
        {
            match = await matches.FirstOrDefaultAsync(
                candidate => candidate.MatchRequestId == request.Id,
                cancellationToken);
        }

        DateTime nowUtc = dateTimeProvider.UtcNow;
        MatchRequestStatus effectiveStatus = MatchRequestExpiry.GetEffectiveStatus(request, nowUtc);
        MatchRequestDto dto = request
            .ToDto(requestingTeam, opponentTeam, effectiveStatus, match)
            .WithLinks(linkBuilder.BuildMatchRequestLinks(new MatchRequestLinkContext(
                request.Id,
                request.RequestingTeamId,
                request.OpponentTeamId,
                effectiveStatus,
                request.ExpiresAtUtc,
                match?.Id,
                query.CallerUserId,
                requestingTeam.ManagerId,
                opponentTeam.ManagerId,
                nowUtc)));

        return Result.Success(dto);
    }
}

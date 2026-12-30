using FootyConnect.Application.Abstractions.Queries;
using FootyConnect.Application.Common.Links;
using FootyConnect.Application.Common.Results;
using FootyConnect.Application.Matches.DTOs;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Repositories;

namespace FootyConnect.Application.Matches.Get;

public sealed class GetMatchQueryHandler(
    IMatchRepository matchRepository,
    IResourceLinkBuilder linkBuilder)
    : IQueryHandler<GetMatchQuery, MatchDto>
{
    public async Task<Result<MatchDto>> HandleAsync(
        GetMatchQuery query,
        CancellationToken cancellationToken)
    {
        Match? match = await matchRepository.GetDetailAsync(query.MatchId, cancellationToken);
        if (match is null)
        {
            return Result.Failure<MatchDto>(new Error(ErrorType.NotFoundError, "Match not found."));
        }

        Team teamA = match.TeamA;
        Team teamB = match.TeamB;
        if (teamA.ManagerId != query.CallerUserId && teamB.ManagerId != query.CallerUserId)
        {
            return Result.Failure<MatchDto>(new Error(
                ErrorType.ForbiddenError,
                "Only a manager of either team can view this match."));
        }

        var links = linkBuilder.BuildMatchLinks(new MatchLinkContext(
            match.Id,
            match.TeamAId,
            match.TeamBId,
            match.MatchRequestId,
            match.Status,
            query.CallerUserId,
            teamA.ManagerId,
            teamB.ManagerId));

        return Result.Success(match.ToDto(teamA, teamB, match.MatchRequest, links));
    }
}

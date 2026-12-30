using FootyConnect.Application.Common.Links;
using FootyConnect.Application.MatchRequests.DTOs;
using FootyConnect.Domain.Entities;

namespace FootyConnect.Application.Matches.DTOs;

public static class MatchDtoMappingConfiguration
{
    public static MatchDto ToDto(
        this Match match,
        Team teamA,
        Team teamB,
        MatchRequest request,
        IReadOnlyDictionary<string, LinkDto> links)
    {
        Team requestingTeam = request.RequestingTeamId == teamA.Id ? teamA : teamB;
        Team opponentTeam = request.OpponentTeamId == teamA.Id ? teamA : teamB;

        return new MatchDto
        {
            Id = match.Id,
            TeamA = new MatchTeamDto
            {
                Id = teamA.Id,
                Name = teamA.Name
            },
            TeamB = new MatchTeamDto
            {
                Id = teamB.Id,
                Name = teamB.Name
            },
            StartUtc = match.StartUtc,
            EndUtc = match.EndUtc,
            MatchFormat = match.MatchFormat,
            Status = match.Status,
            ConfirmedAtUtc = match.ConfirmedAtUtc,
            CancelledAtUtc = match.CancelledAtUtc,
            CancellationReason = match.CancellationReason,
            Request = request.ToSummaryDto(requestingTeam, opponentTeam),
            Links = links
        };
    }
}

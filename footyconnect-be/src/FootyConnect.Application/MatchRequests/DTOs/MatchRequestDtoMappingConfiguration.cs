using FootyConnect.Application.Common.Links;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;

namespace FootyConnect.Application.MatchRequests.DTOs;

public static class MatchRequestDtoMappingConfiguration
{
    public static MatchRequestDto ToDto(
        this MatchRequest request,
        Team requestingTeam,
        Team opponentTeam,
        MatchRequestStatus effectiveStatus,
        Match? match)
    {
        return new MatchRequestDto
        {
            Id = request.Id,
            RequestingTeam = new MatchRequestTeamDto
            {
                Id = requestingTeam.Id,
                Name = requestingTeam.Name
            },
            OpponentTeam = new MatchRequestTeamDto
            {
                Id = opponentTeam.Id,
                Name = opponentTeam.Name
            },
            ProposedStartUtc = request.ProposedStartUtc,
            ProposedEndUtc = request.ProposedEndUtc,
            MatchFormat = request.MatchFormat,
            Message = request.Message,
            Status = effectiveStatus,
            ExpiresAtUtc = request.ExpiresAtUtc,
            RespondedAtUtc = request.RespondedAtUtc,
            CreatedAtUtc = request.CreatedAtUtc,
            Match = match is null
                ? null
                : new MatchSummaryDto
                {
                    Id = match.Id,
                    StartUtc = match.StartUtc,
                    EndUtc = match.EndUtc,
                    MatchFormat = match.MatchFormat,
                    Status = match.Status
                }
        };
    }

    public static MatchRequestSummaryDto ToSummaryDto(
        this MatchRequest request,
        Team requestingTeam,
        Team opponentTeam)
    {
        return new MatchRequestSummaryDto
        {
            Id = request.Id,
            RequestingTeam = new MatchRequestTeamDto
            {
                Id = requestingTeam.Id,
                Name = requestingTeam.Name
            },
            OpponentTeam = new MatchRequestTeamDto
            {
                Id = opponentTeam.Id,
                Name = opponentTeam.Name
            },
            ProposedStartUtc = request.ProposedStartUtc,
            ProposedEndUtc = request.ProposedEndUtc,
            MatchFormat = request.MatchFormat,
            Message = request.Message,
            Status = request.Status,
            ExpiresAtUtc = request.ExpiresAtUtc,
            RespondedAtUtc = request.RespondedAtUtc,
            CreatedAtUtc = request.CreatedAtUtc
        };
    }

    public static MatchRequestDto WithLinks(
        this MatchRequestDto dto,
        IReadOnlyDictionary<string, LinkDto> links)
    {
        return new MatchRequestDto
        {
            Id = dto.Id,
            RequestingTeam = dto.RequestingTeam,
            OpponentTeam = dto.OpponentTeam,
            ProposedStartUtc = dto.ProposedStartUtc,
            ProposedEndUtc = dto.ProposedEndUtc,
            MatchFormat = dto.MatchFormat,
            Message = dto.Message,
            Status = dto.Status,
            ExpiresAtUtc = dto.ExpiresAtUtc,
            RespondedAtUtc = dto.RespondedAtUtc,
            CreatedAtUtc = dto.CreatedAtUtc,
            Match = dto.Match,
            Links = links
        };
    }
}

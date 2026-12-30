using FootyConnect.Application.Abstractions.Commands;
using FootyConnect.Application.MatchRequests.DTOs;
using FootyConnect.Domain.Enums;

namespace FootyConnect.Application.MatchRequests.Create;

public sealed record CreateMatchRequestCommand(
    Guid CallerUserId,
    Guid RequestingTeamId,
    Guid OpponentTeamId,
    DateTime ProposedStartUtc,
    DateTime ProposedEndUtc,
    MatchFormat MatchFormat,
    string? Message = null) : ICommand<MatchRequestDto>;

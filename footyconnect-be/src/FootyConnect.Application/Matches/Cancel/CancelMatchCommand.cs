using FootyConnect.Application.Abstractions.Commands;

namespace FootyConnect.Application.Matches.Cancel;

public sealed record CancelMatchCommand(
    Guid MatchId,
    Guid CallerUserId,
    string? Reason = null) : ICommand;

using FootyConnect.Application.Abstractions.Commands;

namespace FootyConnect.Application.MatchRequests.Cancel;

public sealed record CancelMatchRequestCommand(Guid RequestId, Guid CallerUserId) : ICommand;

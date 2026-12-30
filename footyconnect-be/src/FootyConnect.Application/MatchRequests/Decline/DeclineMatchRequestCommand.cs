using FootyConnect.Application.Abstractions.Commands;

namespace FootyConnect.Application.MatchRequests.Decline;

public sealed record DeclineMatchRequestCommand(Guid RequestId, Guid CallerUserId) : ICommand;

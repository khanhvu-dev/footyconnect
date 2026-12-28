using FootyConnect.Application.Abstractions.Commands;

namespace FootyConnect.Application.MatchRequests.Accept;

public sealed record AcceptMatchRequestCommand(Guid RequestId, Guid CallerUserId) : ICommand;

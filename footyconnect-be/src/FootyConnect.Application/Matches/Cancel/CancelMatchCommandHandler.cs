using FootyConnect.Application.Abstractions;
using FootyConnect.Application.Abstractions.Commands;
using FootyConnect.Application.Common.Results;
using FootyConnect.CrossCuttingConcerns.DateTimes;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;
using FootyConnect.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace FootyConnect.Application.Matches.Cancel;

public sealed class CancelMatchCommandHandler(
    IMatchRepository matchRepository,
    IRepository<Match, Guid> matches,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    IDiscoveryCacheInvalidator discoveryCacheInvalidator)
    : ICommandHandler<CancelMatchCommand>
{
    public async Task<Result> HandleAsync(
        CancelMatchCommand command,
        CancellationToken cancellationToken)
    {
        Match? match = await matchRepository.GetDetailAsync(command.MatchId, cancellationToken);
        if (match is null)
        {
            return Result.Failure(new Error(ErrorType.NotFoundError, "Match not found."));
        }

        if (match.TeamA.ManagerId != command.CallerUserId
            && match.TeamB.ManagerId != command.CallerUserId)
        {
            return Result.Failure(new Error(
                ErrorType.ForbiddenError,
                "Only a manager of either team can cancel this match."));
        }

        if (match.Status is not (MatchStatus.Scheduled or MatchStatus.Confirmed))
        {
            return Result.Failure(new Error(
                ErrorType.ConflictError,
                "Only scheduled or confirmed matches can be cancelled."));
        }

        match.Status = MatchStatus.Cancelled;
        match.CancelledAtUtc = dateTimeProvider.UtcNow;
        match.CancelledByUserId = command.CallerUserId;
        match.CancellationReason = command.Reason;
        await matches.UpdateAsync(match, cancellationToken);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure(new Error(
                ErrorType.ConflictError,
                "The match was modified by another operation."));
        }

        discoveryCacheInvalidator.Invalidate();

        return Result.Success();
    }
}

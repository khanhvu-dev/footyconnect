using FootyConnect.Application.Abstractions;
using FootyConnect.Application.Abstractions.Commands;
using FootyConnect.Application.Common.Results;
using FootyConnect.CrossCuttingConcerns.DateTimes;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;
using FootyConnect.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace FootyConnect.Application.MatchRequests.Decline;

public sealed class DeclineMatchRequestCommandHandler(
    IMatchRequestRepository matchRequestRepository,
    ITeamRepository teamRepository,
    IRepository<MatchRequest, Guid> matchRequests,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    IDiscoveryCacheInvalidator discoveryCacheInvalidator)
    : ICommandHandler<DeclineMatchRequestCommand>
{
    public async Task<Result> HandleAsync(
        DeclineMatchRequestCommand command,
        CancellationToken cancellationToken)
    {
        MatchRequest? request = await matchRequestRepository.GetByIdAsync(command.RequestId, cancellationToken);
        if (request is null)
        {
            return Result.Failure(new Error(ErrorType.NotFoundError, "Match request not found."));
        }

        Team? opponentTeam = await teamRepository.GetByIdAsync(request.OpponentTeamId, cancellationToken);
        if (opponentTeam is null)
        {
            return Result.Failure(new Error(ErrorType.NotFoundError, "Opponent team not found."));
        }

        if (opponentTeam.ManagerId != command.CallerUserId)
        {
            return Result.Failure(new Error(
                ErrorType.ForbiddenError,
                "Only the opponent team manager can decline this request."));
        }

        if (request.Status != MatchRequestStatus.Pending)
        {
            return Result.Failure(new Error(
                ErrorType.ConflictError,
                "Only pending match requests can be declined."));
        }

        DateTime nowUtc = dateTimeProvider.UtcNow;
        if (MatchRequestExpiry.IsExpired(request, nowUtc))
        {
            return Result.Failure(new Error(ErrorType.ConflictError, "The match request has expired."));
        }

        request.Status = MatchRequestStatus.Declined;
        request.RespondedAtUtc = nowUtc;
        request.RespondedByUserId = command.CallerUserId;
        await matchRequests.UpdateAsync(request, cancellationToken);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure(new Error(
                ErrorType.ConflictError,
                "The match request was modified by another operation."));
        }

        discoveryCacheInvalidator.Invalidate();

        return Result.Success();
    }
}

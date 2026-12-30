using FootyConnect.Application.Abstractions;
using FootyConnect.Application.Abstractions.Commands;
using FootyConnect.Application.Common.Results;
using FootyConnect.CrossCuttingConcerns.DateTimes;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;
using FootyConnect.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace FootyConnect.Application.MatchRequests.Cancel;

public sealed class CancelMatchRequestCommandHandler(
    IMatchRequestRepository matchRequestRepository,
    ITeamRepository teamRepository,
    IRepository<MatchRequest, Guid> matchRequests,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    IDiscoveryCacheInvalidator discoveryCacheInvalidator)
    : ICommandHandler<CancelMatchRequestCommand>
{
    public async Task<Result> HandleAsync(
        CancelMatchRequestCommand command,
        CancellationToken cancellationToken)
    {
        MatchRequest? request = await matchRequestRepository.GetByIdAsync(command.RequestId, cancellationToken);
        if (request is null)
        {
            return Result.Failure(new Error(ErrorType.NotFoundError, "Match request not found."));
        }

        Team? requestingTeam = await teamRepository.GetByIdAsync(request.RequestingTeamId, cancellationToken);
        if (requestingTeam is null)
        {
            return Result.Failure(new Error(ErrorType.NotFoundError, "Requesting team not found."));
        }

        if (requestingTeam.ManagerId != command.CallerUserId)
        {
            return Result.Failure(new Error(
                ErrorType.ForbiddenError,
                "Only the requesting team manager can cancel this request."));
        }

        if (request.Status != MatchRequestStatus.Pending)
        {
            return Result.Failure(new Error(
                ErrorType.ConflictError,
                "Only pending match requests can be cancelled."));
        }

        DateTime nowUtc = dateTimeProvider.UtcNow;
        if (MatchRequestExpiry.IsExpired(request, nowUtc))
        {
            return Result.Failure(new Error(ErrorType.ConflictError, "The match request has expired."));
        }

        request.Status = MatchRequestStatus.Cancelled;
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

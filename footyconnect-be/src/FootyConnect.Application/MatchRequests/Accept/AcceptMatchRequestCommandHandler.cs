using FootyConnect.Application.Abstractions;
using FootyConnect.Application.Abstractions.Commands;
using FootyConnect.Application.Common.Results;
using FootyConnect.CrossCuttingConcerns.DateTimes;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;
using FootyConnect.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace FootyConnect.Application.MatchRequests.Accept;

public class AcceptMatchRequestCommandHandler(
    IUnitOfWork unitOfWork,
    IMatchRequestRepository matchRequestRepository,
    IRepository<MatchRequest, Guid> matchRequests,
    ITeamRepository teamRepository,
    IMatchRepository matchRepository,
    IRepository<Match, Guid> matches,
    IDateTimeProvider dateTimeProvider,
    IDiscoveryCacheInvalidator discoveryCacheInvalidator)
    : ICommandHandler<AcceptMatchRequestCommand>
{
    public async Task<Result> HandleAsync(AcceptMatchRequestCommand command, CancellationToken cancellationToken)
    {
        try
        {
            Result result = await unitOfWork.ExecuteInTransactionAsync(
                async ct => await AcceptAsync(command, ct),
                IsolationLevel.Serializable,
                cancellationToken);

            if (result.IsSuccess)
            {
                discoveryCacheInvalidator.Invalidate();
            }

            return result;
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure(new Error(
                ErrorType.ConflictError,
                "The match request was modified by another operation."));
        }
    }

    private async Task<Result> AcceptAsync(AcceptMatchRequestCommand command, CancellationToken cancellationToken)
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
                "Only the opponent team manager can accept this request."));
        }

        if (request.Status != MatchRequestStatus.Pending)
        {
            return Result.Failure(new Error(
                ErrorType.ConflictError,
                "Only pending match requests can be accepted."));
        }

        DateTime nowUtc = dateTimeProvider.UtcNow;
        if (MatchRequestExpiry.IsExpired(request, nowUtc))
        {
            return Result.Failure(new Error(ErrorType.ConflictError, "The match request has expired."));
        }

        bool requestingTeamBusy = await matchRepository.HasOverlappingMatchAsync(
            request.RequestingTeamId,
            request.ProposedStartUtc,
            request.ProposedEndUtc,
            cancellationToken);

        if (requestingTeamBusy)
        {
            return Result.Failure(new Error(
                ErrorType.ConflictError,
                "A team already has a match overlapping the proposed window."));
        }

        bool opponentTeamBusy = await matchRepository.HasOverlappingMatchAsync(
            request.OpponentTeamId,
            request.ProposedStartUtc,
            request.ProposedEndUtc,
            cancellationToken);

        if (opponentTeamBusy)
        {
            return Result.Failure(new Error(
                ErrorType.ConflictError,
                "A team already has a match overlapping the proposed window."));
        }

        Guid requestId = request.Id;
        Guid requestingTeamId = request.RequestingTeamId;
        Guid opponentTeamId = request.OpponentTeamId;
        DateTime proposedStartUtc = request.ProposedStartUtc;
        DateTime proposedEndUtc = request.ProposedEndUtc;

        List<MatchRequest> overlappingPending = await matchRequests.ToListAsync(
            matchRequests.GetQueryableSet()
                .Where(candidate =>
                    candidate.Id != requestId
                    && candidate.Status == MatchRequestStatus.Pending
                    && candidate.ExpiresAtUtc > nowUtc
                    && candidate.ProposedStartUtc < proposedEndUtc
                    && candidate.ProposedEndUtc > proposedStartUtc
                    && (candidate.RequestingTeamId == requestingTeamId
                        || candidate.OpponentTeamId == requestingTeamId
                        || candidate.RequestingTeamId == opponentTeamId
                        || candidate.OpponentTeamId == opponentTeamId)),
            cancellationToken);

        request.Status = MatchRequestStatus.Accepted;
        request.RespondedAtUtc = nowUtc;
        request.RespondedByUserId = command.CallerUserId;
        await matchRequests.UpdateAsync(request, cancellationToken);

        foreach (MatchRequest pending in overlappingPending)
        {
            pending.Status = MatchRequestStatus.Declined;
            pending.RespondedAtUtc = nowUtc;
            await matchRequests.UpdateAsync(pending, cancellationToken);
        }

        var match = new Match
        {
            Id = Guid.NewGuid(),
            MatchRequestId = request.Id,
            TeamAId = request.RequestingTeamId,
            TeamBId = request.OpponentTeamId,
            StartUtc = request.ProposedStartUtc,
            EndUtc = request.ProposedEndUtc,
            MatchFormat = request.MatchFormat,
            Status = MatchStatus.Scheduled
        };
        await matches.AddAsync(match, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

using FootyConnect.Application.Abstractions;
using FootyConnect.Application.Abstractions.Commands;
using FootyConnect.Application.Common.Links;
using FootyConnect.Application.Common.Results;
using FootyConnect.Application.MatchRequests.DTOs;
using FootyConnect.CrossCuttingConcerns.DateTimes;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;
using FootyConnect.Domain.Exceptions;
using FootyConnect.Domain.Repositories;

namespace FootyConnect.Application.MatchRequests.Create;

public sealed class CreateMatchRequestCommandHandler(
    IMatchRequestFactory matchRequestFactory,
    ITeamRepository teamRepository,
    IMatchRepository matchRepository,
    IRepository<MatchRequest, Guid> matchRequests,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    IResourceLinkBuilder linkBuilder,
    IDiscoveryCacheInvalidator discoveryCacheInvalidator)
    : ICommandHandler<CreateMatchRequestCommand, MatchRequestDto>
{
    public async Task<Result<MatchRequestDto>> HandleAsync(
        CreateMatchRequestCommand command,
        CancellationToken cancellationToken)
    {
        Team? requestingTeam = await teamRepository.GetByIdAsync(command.RequestingTeamId, cancellationToken);
        if (requestingTeam is null)
        {
            return Result.Failure<MatchRequestDto>(
                new Error(ErrorType.NotFoundError, "Requesting team not found."));
        }

        if (requestingTeam.ManagerId != command.CallerUserId)
        {
            return Result.Failure<MatchRequestDto>(
                new Error(ErrorType.ForbiddenError, "Only the requesting team manager can create a match request."));
        }

        Team? opponentTeam = await teamRepository.GetByIdAsync(command.OpponentTeamId, cancellationToken);
        if (opponentTeam is null)
        {
            return Result.Failure<MatchRequestDto>(
                new Error(ErrorType.NotFoundError, "Opponent team not found."));
        }

        if (requestingTeam.Id == opponentTeam.Id)
        {
            return Result.Failure<MatchRequestDto>(
                new Error(ErrorType.ValidationError, "The requesting team and opponent team must be different."));
        }

        if (requestingTeam.MatchFormat != command.MatchFormat || opponentTeam.MatchFormat != command.MatchFormat)
        {
            return Result.Failure<MatchRequestDto>(
                new Error(ErrorType.ValidationError, "Both teams must use the proposed match format."));
        }

        bool requestingTeamBusy = await matchRepository.HasOverlappingMatchAsync(
            requestingTeam.Id,
            command.ProposedStartUtc,
            command.ProposedEndUtc,
            cancellationToken);
        if (requestingTeamBusy)
        {
            return Result.Failure<MatchRequestDto>(
                new Error(ErrorType.ConflictError, "A team already has a match overlapping the proposed window."));
        }

        bool opponentTeamBusy = await matchRepository.HasOverlappingMatchAsync(
            opponentTeam.Id,
            command.ProposedStartUtc,
            command.ProposedEndUtc,
            cancellationToken);
        if (opponentTeamBusy)
        {
            return Result.Failure<MatchRequestDto>(
                new Error(ErrorType.ConflictError, "A team already has a match overlapping the proposed window."));
        }

        MatchRequest request = matchRequestFactory.Create(
            command.RequestingTeamId,
            command.OpponentTeamId,
            command.ProposedStartUtc,
            command.ProposedEndUtc,
            command.MatchFormat,
            command.Message,
            command.CallerUserId);

        await matchRequests.AddAsync(request, cancellationToken);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicatePendingMatchRequestException)
        {
            return Result.Failure<MatchRequestDto>(new Error(
                ErrorType.ConflictError,
                "A pending match request for the same teams and start time already exists."));
        }

        discoveryCacheInvalidator.Invalidate();

        DateTime nowUtc = dateTimeProvider.UtcNow;
        MatchRequestStatus effectiveStatus = MatchRequestExpiry.GetEffectiveStatus(request, nowUtc);
        MatchRequestDto dto = request
            .ToDto(requestingTeam, opponentTeam, effectiveStatus, match: null)
            .WithLinks(linkBuilder.BuildMatchRequestLinks(new MatchRequestLinkContext(
                request.Id,
                request.RequestingTeamId,
                request.OpponentTeamId,
                effectiveStatus,
                request.ExpiresAtUtc,
                null,
                command.CallerUserId,
                requestingTeam.ManagerId,
                opponentTeam.ManagerId,
                nowUtc)));

        return Result.Success(dto);
    }
}

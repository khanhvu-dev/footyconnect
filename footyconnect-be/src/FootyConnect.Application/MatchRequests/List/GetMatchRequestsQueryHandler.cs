using FootyConnect.Application.Abstractions.Queries;
using FootyConnect.Application.Common;
using FootyConnect.Application.Common.Links;
using FootyConnect.Application.Common.Results;
using FootyConnect.Application.MatchRequests.DTOs;
using FootyConnect.CrossCuttingConcerns.DateTimes;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;
using FootyConnect.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace FootyConnect.Application.MatchRequests.List;

public sealed class GetMatchRequestsQueryHandler(
    IRepository<MatchRequest, Guid> matchRequests,
    IRepository<Team, Guid> teams,
    IDateTimeProvider dateTimeProvider,
    IResourceLinkBuilder linkBuilder)
    : IQueryHandler<GetMatchRequestsQuery, PagedResult<MatchRequestDto>>
{
    public async Task<Result<PagedResult<MatchRequestDto>>> HandleAsync(
        GetMatchRequestsQuery query,
        CancellationToken cancellationToken)
    {
        (int page, int pageSize) = MatchRequestPaging.Resolve(query);
        DateTime nowUtc = dateTimeProvider.UtcNow;

        var managedTeamIds = await teams.ToListAsync(
            teams.GetQueryableSet()
                .Where(team => team.ManagerId == query.CallerUserId)
                .Select(team => team.Id),
            cancellationToken);

        IQueryable<MatchRequest> filtered = matchRequests.GetQueryableSet().AsNoTracking();

        if (query.Direction == MatchRequestDirection.Outgoing)
        {
            filtered = filtered.Where(request => managedTeamIds.Contains(request.RequestingTeamId));
        }
        else if (query.Direction == MatchRequestDirection.Incoming)
        {
            filtered = filtered.Where(request => managedTeamIds.Contains(request.OpponentTeamId));
        }
        else
        {
            filtered = filtered.Where(request =>
                managedTeamIds.Contains(request.RequestingTeamId)
                || managedTeamIds.Contains(request.OpponentTeamId));
        }

        if (query.Status == MatchRequestStatus.Expired)
        {
            filtered = filtered.Where(request =>
                request.Status == MatchRequestStatus.Expired
                || (request.Status == MatchRequestStatus.Pending && request.ExpiresAtUtc <= nowUtc));
        }
        else if (query.Status == MatchRequestStatus.Pending)
        {
            filtered = filtered.Where(request =>
                request.Status == MatchRequestStatus.Pending && request.ExpiresAtUtc > nowUtc);
        }
        else if (query.Status.HasValue)
        {
            MatchRequestStatus status = query.Status.Value;
            filtered = filtered.Where(request => request.Status == status);
        }

        int total = await filtered.CountAsync(cancellationToken);

        var rows = await matchRequests.ToListAsync(
            filtered
                .Include(request => request.RequestingTeam)
                .Include(request => request.OpponentTeam)
                .Include(request => request.Match)
                .OrderByDescending(request => request.CreatedAtUtc)
                .ThenBy(request => request.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize),
            cancellationToken);

        var items = rows
            .Select(request =>
            {
                MatchRequestStatus effectiveStatus = MatchRequestExpiry.GetEffectiveStatus(request, nowUtc);
                return request
                    .ToDto(request.RequestingTeam, request.OpponentTeam, effectiveStatus, request.Match)
                    .WithLinks(linkBuilder.BuildMatchRequestLinks(new MatchRequestLinkContext(
                        request.Id,
                        request.RequestingTeamId,
                        request.OpponentTeamId,
                        effectiveStatus,
                        request.ExpiresAtUtc,
                        request.Match?.Id,
                        query.CallerUserId,
                        request.RequestingTeam.ManagerId,
                        request.OpponentTeam.ManagerId,
                        nowUtc)));
            })
            .ToList();

        var pagedResult = new PagedResult<MatchRequestDto>(items, total, page, pageSize)
        {
            Links = linkBuilder.BuildMatchRequestCollectionLinks(query, page, pageSize, total)
        };

        return Result.Success(pagedResult);
    }
}

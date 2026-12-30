using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FootyConnect.Persistence.Queries;

public static class CompiledQueries
{
    public static readonly Func<FootyConnectDbContext, Guid, Task<Team?>> TeamById =
        EF.CompileAsyncQuery((FootyConnectDbContext dbContext, Guid teamId) =>
            dbContext.Teams.FirstOrDefault(team => team.Id == teamId));

    public static readonly Func<FootyConnectDbContext, Guid, Task<MatchRequest?>> MatchRequestById =
        EF.CompileAsyncQuery((FootyConnectDbContext dbContext, Guid requestId) =>
            dbContext.MatchRequests.FirstOrDefault(request => request.Id == requestId));

    public static readonly Func<FootyConnectDbContext, Guid, DateTime, DateTime, Task<bool>> HasOverlappingMatch =
        EF.CompileAsyncQuery((FootyConnectDbContext dbContext, Guid teamId, DateTime startUtc, DateTime endUtc) =>
            dbContext.Matches.Any(match =>
                (match.TeamAId == teamId || match.TeamBId == teamId)
                && (match.Status == MatchStatus.Scheduled || match.Status == MatchStatus.Confirmed)
                && match.StartUtc < endUtc
                && match.EndUtc > startUtc));
}

using FootyConnect.CrossCuttingConcerns.DateTimes;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Repositories;
using FootyConnect.Persistence.Queries;
using Microsoft.EntityFrameworkCore;

namespace FootyConnect.Persistence.Repositories;

public class MatchRepository(FootyConnectDbContext dbContext, IDateTimeProvider dateTimeProvider)
    : Repository<Match, Guid>(dbContext, dateTimeProvider), IMatchRepository
{
    public async Task<Match?> GetDetailAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Match? match = await DbSet.FirstOrDefaultAsync(match => match.Id == id, cancellationToken);
        if (match is null)
        {
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();
        match.TeamA = (await CompiledQueries.TeamById(DbContext, match.TeamAId))!;

        cancellationToken.ThrowIfCancellationRequested();
        match.TeamB = (await CompiledQueries.TeamById(DbContext, match.TeamBId))!;

        cancellationToken.ThrowIfCancellationRequested();
        match.MatchRequest = (await CompiledQueries.MatchRequestById(DbContext, match.MatchRequestId))!;

        return match;
    }

    public async Task<bool> HasOverlappingMatchAsync(
        Guid teamId,
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return await CompiledQueries.HasOverlappingMatch(DbContext, teamId, startUtc, endUtc);
    }
}

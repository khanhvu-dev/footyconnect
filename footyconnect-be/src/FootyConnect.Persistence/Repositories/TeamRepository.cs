using FootyConnect.CrossCuttingConcerns.DateTimes;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Repositories;
using FootyConnect.Persistence.Queries;

namespace FootyConnect.Persistence.Repositories;

public class TeamRepository(FootyConnectDbContext dbContext, IDateTimeProvider dateTimeProvider)
    : Repository<Team, Guid>(dbContext, dateTimeProvider), ITeamRepository
{
    public override async Task<Team?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return await CompiledQueries.TeamById(DbContext, id);
    }
}

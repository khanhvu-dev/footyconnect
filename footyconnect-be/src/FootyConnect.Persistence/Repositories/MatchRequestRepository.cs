using FootyConnect.CrossCuttingConcerns.DateTimes;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Repositories;
using FootyConnect.Persistence.Queries;

namespace FootyConnect.Persistence.Repositories;

public class MatchRequestRepository(FootyConnectDbContext dbContext, IDateTimeProvider dateTimeProvider)
    : Repository<MatchRequest, Guid>(dbContext, dateTimeProvider), IMatchRequestRepository
{
    public override async Task<MatchRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return await CompiledQueries.MatchRequestById(DbContext, id);
    }
}

using FootyConnect.Domain.Entities;

namespace FootyConnect.Domain.Repositories;

public interface IMatchRequestRepository
{
    Task<MatchRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}

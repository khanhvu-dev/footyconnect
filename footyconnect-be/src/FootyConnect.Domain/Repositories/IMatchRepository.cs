using FootyConnect.Domain.Entities;

namespace FootyConnect.Domain.Repositories;

public interface IMatchRepository
{
    Task<Match?> GetDetailAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> HasOverlappingMatchAsync(Guid teamId, DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken = default);
}

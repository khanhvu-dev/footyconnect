using FootyConnect.Domain.Entities;

namespace FootyConnect.Domain.Repositories;

public interface ITeamRepository
{
    Task<Team?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}

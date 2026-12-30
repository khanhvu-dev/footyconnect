using FootyConnect.Domain.Entities;

namespace FootyConnect.Application.Abstractions;

public interface IIdempotencyStore
{
    Task<IdempotencyRecord?> TryGetAsync(
        Guid userId,
        string key,
        CancellationToken cancellationToken = default);

    Task<bool> SaveAsync(
        IdempotencyRecord record,
        CancellationToken cancellationToken = default);
}

namespace FootyConnect.Domain.Repositories;

public interface IDiscoveryRepository
{
    Task<DiscoveryPage> GetTeamsAsync(DiscoveryFilter filter, CancellationToken cancellationToken = default);
}

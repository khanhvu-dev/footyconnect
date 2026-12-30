using FootyConnect.Application.Common;
using FootyConnect.Application.Discovery.DTOs;

namespace FootyConnect.Application.Abstractions;

public interface IDiscoveryCache
{
    Task<PagedResult<DiscoveryTeamDto>?> GetAsync(string key, CancellationToken cancellationToken = default);
    Task SetAsync(string key, PagedResult<DiscoveryTeamDto> value, CancellationToken cancellationToken = default);
}

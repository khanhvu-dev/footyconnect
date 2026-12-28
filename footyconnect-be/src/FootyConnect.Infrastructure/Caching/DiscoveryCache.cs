using FootyConnect.Application.Abstractions;
using FootyConnect.Application.Common;
using FootyConnect.Application.Discovery.DTOs;
using FootyConnect.Infrastructure.ConfigurationOptions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace FootyConnect.Infrastructure.Caching;

public sealed class DiscoveryCache : IDiscoveryCache, IDiscoveryCacheInvalidator
{
    private readonly IMemoryCache _cache;
    private readonly TimeSpan _ttl;
    private readonly object _invalidationLock = new();
    private CancellationTokenSource _invalidationSource = new();

    public DiscoveryCache(IMemoryCache cache, IOptions<DiscoveryOptions> options)
    {
        _cache = cache;
        _ttl = TimeSpan.FromSeconds(Math.Max(0, options.Value.CacheSeconds));
    }

    public Task<PagedResult<DiscoveryTeamDto>?> GetAsync(
        string key,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _cache.TryGetValue(key, out PagedResult<DiscoveryTeamDto>? value);

        return Task.FromResult(value);
    }

    public Task SetAsync(
        string key,
        PagedResult<DiscoveryTeamDto> value,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_ttl <= TimeSpan.Zero)
        {
            return Task.CompletedTask;
        }

        lock (_invalidationLock)
        {
            var entryOptions = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = _ttl
            };
            entryOptions.AddExpirationToken(new CancellationChangeToken(_invalidationSource.Token));

            _cache.Set(key, value, entryOptions);
        }

        return Task.CompletedTask;
    }

    public void Invalidate()
    {
        lock (_invalidationLock)
        {
            CancellationTokenSource previous = _invalidationSource;
            _invalidationSource = new CancellationTokenSource();
            previous.Cancel();
            previous.Dispose();
        }
    }
}

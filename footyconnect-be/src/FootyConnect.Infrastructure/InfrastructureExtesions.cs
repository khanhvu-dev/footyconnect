using FootyConnect.Application.Abstractions;
using FootyConnect.CrossCuttingConcerns.DateTimes;
using FootyConnect.Infrastructure.Authentication;
using FootyConnect.Infrastructure.Caching;
using FootyConnect.Infrastructure.ConfigurationOptions;
using FootyConnect.Infrastructure.DateTimes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace FootyConnect.Infrastructure;

public static class InfrastructureExtesions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddDateTimeProvider();
        services.AddJwtProvider();
        services.AddPasswordHasher();
        services.AddDiscoveryCache();
        services.AddOptions<MatchRequestOptions>();
        services.AddSingleton<IMatchRequestSettings>(provider =>
            provider.GetRequiredService<IOptions<MatchRequestOptions>>().Value);

        return services;
    }

    public static IServiceCollection AddDiscoveryCache(this IServiceCollection services)
    {
        services.AddOptions<DiscoveryOptions>();
        services.AddSingleton<IDiscoveryFeedSettings>(provider =>
            provider.GetRequiredService<IOptions<DiscoveryOptions>>().Value);
        services.AddSingleton<DiscoveryCache>();
        services.AddKeyedSingleton<IDiscoveryCache>(
            DiscoveryCacheKeys.Feed,
            (provider, _) => provider.GetRequiredService<DiscoveryCache>());
        services.AddSingleton<IDiscoveryCacheInvalidator>(provider =>
            provider.GetRequiredService<DiscoveryCache>());

        return services;
    }

    public static IServiceCollection AddDateTimeProvider(this IServiceCollection services)
    {
        services.AddSingleton<IDateTimeProvider, DateTimeProvider>();
        return services;
    }

    public static IServiceCollection AddJwtProvider(this IServiceCollection services)
    {
        services.AddSingleton<IJwtProvider, JwtProvider>();
        return services;
    }

    public static IServiceCollection AddPasswordHasher(this IServiceCollection services)
    {
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        return services;
    }
}

using FootyConnect.Application.Abstractions;
using FootyConnect.Domain.Repositories;
using FootyConnect.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FootyConnect.Persistence;

public static class PersistenceExtensions
{
    private const int MaxRetryCount = 5;
    private static readonly TimeSpan MaxRetryDelay = TimeSpan.FromSeconds(10);

    public static IServiceCollection AddPersistence(this IServiceCollection services, string connectionString, int? commandTimeout = null)
    {
        services.AddDbContext<FootyConnectDbContext>(options =>
        {
            options.UseSqlServer(connectionString, sql =>
            {
                sql.EnableRetryOnFailure(MaxRetryCount, MaxRetryDelay, null);
                sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SingleQuery);

                if (commandTimeout.HasValue)
                {
                    sql.CommandTimeout(commandTimeout);
                }
            });
        });

        services.AddRepositories();

        return services;
    }

    public static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        services.AddScoped(typeof(IRepository<,>), typeof(Repository<,>));
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ITeamRepository, TeamRepository>();
        services.AddScoped<IMatchRequestRepository, MatchRequestRepository>();
        services.AddScoped<IMatchRepository, MatchRepository>();
        services.AddScoped<IDiscoveryRepository, DiscoveryRepository>();
        services.AddScoped<IIdempotencyStore, IdempotencyStore>();

        services.AddScoped(typeof(IUnitOfWork), services =>
        {
            return services.GetRequiredService<FootyConnectDbContext>();    
        });

        return services;
    }
}

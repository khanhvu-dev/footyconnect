using FootyConnect.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FootyConnect.IntegrationTests.Infrastructure;

public static class DatabaseReset
{
    public static async Task MigrateAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        await dbContext.Database.MigrateAsync(cancellationToken);
    }

    public static async Task ClearAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        await ClearAsync(dbContext, cancellationToken);
    }

    public static async Task ClearAsync(FootyConnectDbContext dbContext, CancellationToken cancellationToken = default)
    {
        await dbContext.IdempotencyRecords.ExecuteDeleteAsync(cancellationToken);
        await dbContext.Matches.ExecuteDeleteAsync(cancellationToken);
        await dbContext.MatchRequests.ExecuteDeleteAsync(cancellationToken);
        await dbContext.TeamMembers.ExecuteDeleteAsync(cancellationToken);
        await dbContext.Teams.ExecuteDeleteAsync(cancellationToken);
        await dbContext.Users.ExecuteDeleteAsync(cancellationToken);
        await dbContext.FootballPitches.ExecuteDeleteAsync(cancellationToken);
    }

    public static async Task MigrateAndClearAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await MigrateAsync(services, cancellationToken);
        await ClearAsync(services, cancellationToken);
    }
}

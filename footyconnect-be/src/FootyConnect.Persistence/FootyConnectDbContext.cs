using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Data;
using System.Reflection;

namespace FootyConnect.Persistence;

public class FootyConnectDbContext(DbContextOptions<FootyConnectDbContext> options) : DbContext(options), IUnitOfWork
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        return await base.SaveChangesAsync(cancellationToken);
    }

    public async Task BeginTransactionAsync(
        IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
        CancellationToken cancellationToken = default)
    {
        if (Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException("A transaction is already active for this unit of work.");
        }

        await Database.BeginTransactionAsync(isolationLevel, cancellationToken);
    }

    public async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        IDbContextTransaction transaction = Database.CurrentTransaction
            ?? throw new InvalidOperationException("No active transaction to commit.");

        try
        {
            await transaction.CommitAsync(cancellationToken);
        }
        finally
        {
            await transaction.DisposeAsync();
        }
    }

    public async Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        IDbContextTransaction transaction = Database.CurrentTransaction
            ?? throw new InvalidOperationException("No active transaction to roll back.");

        try
        {
            await transaction.RollbackAsync(cancellationToken);
        }
        finally
        {
            await transaction.DisposeAsync();
        }
    }

    public async Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        IsolationLevel isolationLevel,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        if (Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException("A transaction is already active for this unit of work.");
        }

        IExecutionStrategy strategy = Database.CreateExecutionStrategy();
        bool isRetry = false;

        return await strategy.ExecuteAsync(
            async ct =>
            {
                if (isRetry)
                {
                    ChangeTracker.Clear();
                }

                isRetry = true;

                await using IDbContextTransaction transaction =
                    await Database.BeginTransactionAsync(isolationLevel, ct);

                try
                {
                    T result = await operation(ct);
                    await transaction.CommitAsync(ct);
                    return result;
                }
                catch
                {
                    await TryRollbackAsync(transaction);
                    throw;
                }
            },
            cancellationToken);
    }

    private static async Task TryRollbackAsync(IDbContextTransaction transaction)
    {
        try
        {
            await transaction.RollbackAsync(CancellationToken.None);
        }
        catch
        {
            // Preserve the original operation exception; disposal cleans up the transaction.
        }
    }

    public DbSet<User> Users { get; set; }
    public DbSet<Team> Teams { get; set; }
    public DbSet<TeamMember> TeamMembers { get; set; }
    public DbSet<PlayerPosition> PlayerPositions { get; set; }
    public DbSet<MatchRequest> MatchRequests { get; set; }
    public DbSet<Match> Matches { get; set; }
    public DbSet<FootballPitch> FootballPitches { get; set; }
}

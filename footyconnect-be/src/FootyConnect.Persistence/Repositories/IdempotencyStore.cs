using FootyConnect.Application.Abstractions;
using FootyConnect.CrossCuttingConcerns.DateTimes;
using FootyConnect.Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FootyConnect.Persistence.Repositories;

public class IdempotencyStore(
    FootyConnectDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : IIdempotencyStore
{
    public async Task<IdempotencyRecord?> TryGetAsync(
        Guid userId,
        string key,
        CancellationToken cancellationToken = default)
    {
        IdempotencyRecord? record = await dbContext.IdempotencyRecords
            .AsNoTracking()
            .SingleOrDefaultAsync(
                candidate => candidate.UserId == userId && candidate.Key == key,
                cancellationToken);

        if (record is null)
        {
            return null;
        }

        if (record.ExpiresAtUtc <= dateTimeProvider.UtcNow)
        {
            await dbContext.IdempotencyRecords
                .Where(candidate => candidate.Id == record.Id)
                .ExecuteDeleteAsync(cancellationToken);

            return null;
        }

        return record;
    }

    public async Task<bool> SaveAsync(
        IdempotencyRecord record,
        CancellationToken cancellationToken = default)
    {
        record.CreatedAtUtc = dateTimeProvider.UtcNow;
        dbContext.IdempotencyRecords.Add(record);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (IsDuplicateKey(exception))
        {
            dbContext.Entry(record).State = EntityState.Detached;
            return false;
        }
    }

    private static bool IsDuplicateKey(DbUpdateException exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException sqlException
                && sqlException.Number is 2601 or 2627
                && sqlException.Message.Contains(
                    "IX_IdempotencyRecords_UserId_Key",
                    StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}

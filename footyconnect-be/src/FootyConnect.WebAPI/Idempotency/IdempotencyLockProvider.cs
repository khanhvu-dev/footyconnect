namespace FootyConnect.WebAPI.Idempotency;

public sealed class IdempotencyLockProvider
{
    private readonly Dictionary<string, LockEntry> _entries = new(StringComparer.Ordinal);

    public async ValueTask<IAsyncDisposable> AcquireAsync(
        Guid userId,
        string key,
        CancellationToken cancellationToken)
    {
        string lockKey = $"{userId:N}:{key}";
        LockEntry entry;

        lock (_entries)
        {
            if (!_entries.TryGetValue(lockKey, out entry!))
            {
                entry = new LockEntry();
                _entries.Add(lockKey, entry);
            }

            entry.ReferenceCount++;
        }

        try
        {
            await entry.Semaphore.WaitAsync(cancellationToken);
        }
        catch
        {
            ReleaseReference(lockKey, entry);
            throw;
        }

        return new Releaser(this, lockKey, entry);
    }

    private void Release(string lockKey, LockEntry entry)
    {
        entry.Semaphore.Release();
        ReleaseReference(lockKey, entry);
    }

    private void ReleaseReference(string lockKey, LockEntry entry)
    {
        lock (_entries)
        {
            entry.ReferenceCount--;
            if (entry.ReferenceCount == 0)
            {
                _entries.Remove(lockKey);
                entry.Semaphore.Dispose();
            }
        }
    }

    private sealed class LockEntry
    {
        public SemaphoreSlim Semaphore { get; } = new(1, 1);

        public int ReferenceCount { get; set; }
    }

    private sealed class Releaser(
        IdempotencyLockProvider provider,
        string lockKey,
        LockEntry entry) : IAsyncDisposable
    {
        private int _disposed;

        public ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                provider.Release(lockKey, entry);
            }

            return ValueTask.CompletedTask;
        }
    }
}

namespace Source191.Cader.Application;

/// <summary>
/// A pool of slots for git reads: a read waits only for a free slot, holds it only while it runs, so no read waits on
/// another for a slot, and a read still waiting when its caller is cancelled never starts. Each scan or enrichment
/// makes its own and disposes it when it ends.
/// </summary>
public sealed class ReadSlots(int count) : IDisposable
{
    private readonly SemaphoreSlim slots = new(count);

    public async Task<T> InSlotAsync<T>(Func<Task<T>> read, CancellationToken cancellationToken)
    {
        // Checked once the slot is held, not while waiting: a slot freed as the caller is cancelled can reach a waiter before its cancellation does.
        await slots.WaitAsync(CancellationToken.None);
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            return await read();
        }
        finally
        {
            slots.Release();
        }
    }

    public void Dispose() => slots.Dispose();
}
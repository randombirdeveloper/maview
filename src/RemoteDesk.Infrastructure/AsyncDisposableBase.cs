namespace RemoteDesk.Infrastructure;

public abstract class AsyncDisposableBase : IAsyncDisposable
{
    private int _disposed;

    protected bool IsDisposed => Volatile.Read(ref _disposed) == 1;

    public async ValueTask DisposeAsync()
    {
        await DisposeAsyncCore().ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }

    protected virtual async ValueTask DisposeAsyncCore()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1)
        {
            return;
        }

        await DisposeManagedAsync().ConfigureAwait(false);
    }

    protected abstract ValueTask DisposeManagedAsync();

    protected void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(IsDisposed, this);
}

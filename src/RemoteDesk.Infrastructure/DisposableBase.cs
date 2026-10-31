namespace RemoteDesk.Infrastructure;

public abstract class DisposableBase : IDisposable
{
    private int _disposed;

    protected bool IsDisposed => Volatile.Read(ref _disposed) == 1;

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1)
        {
            return;
        }

        if (disposing)
        {
            DisposeManaged();
        }
    }

    protected abstract void DisposeManaged();

    protected void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(IsDisposed, this);
}

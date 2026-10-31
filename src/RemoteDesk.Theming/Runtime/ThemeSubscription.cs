namespace RemoteDesk.Theming.Runtime;

internal sealed class ThemeSubscription(Action onDispose) : IDisposable
{
    private int _disposed;

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0)
        {
            onDispose();
        }
    }
}

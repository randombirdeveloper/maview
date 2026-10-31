namespace RemoteDesk.Extensions.Abstractions;

public abstract class ExtensionBase : IExtension
{
    private int _disposed;

    public abstract ExtensionManifest Manifest { get; }

    protected bool IsLoaded { get; private set; }

    public async ValueTask LoadAsync(IExtensionContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) == 1, this);
        await OnLoadAsync(context, cancellationToken).ConfigureAwait(false);
        IsLoaded = true;
    }

    public async ValueTask UnloadAsync(CancellationToken cancellationToken)
    {
        if (!IsLoaded)
        {
            return;
        }

        await OnUnloadAsync(cancellationToken).ConfigureAwait(false);
        IsLoaded = false;
    }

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

        if (IsLoaded)
        {
            await OnUnloadAsync(CancellationToken.None).ConfigureAwait(false);
            IsLoaded = false;
        }
    }

    protected abstract ValueTask OnLoadAsync(IExtensionContext context, CancellationToken cancellationToken);

    protected abstract ValueTask OnUnloadAsync(CancellationToken cancellationToken);
}

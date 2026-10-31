namespace RemoteDesk.Extensions.Host.Loading;

internal sealed class ExtensionUnloader
{
    public static ValueTask<WeakReference> PrepareUnloadAsync(
        LoadedExtensionHandle handle,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(handle);
        return handle.PrepareUnloadAsync(cancellationToken);
    }
}

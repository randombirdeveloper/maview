namespace RemoteDesk.Extensions.Abstractions;

public interface IExtension : IAsyncDisposable
{
    ExtensionManifest Manifest { get; }

    ValueTask LoadAsync(IExtensionContext context, CancellationToken cancellationToken);

    ValueTask UnloadAsync(CancellationToken cancellationToken);
}

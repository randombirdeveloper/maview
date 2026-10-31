using RemoteDesk.Extensions.Abstractions;
using RemoteDesk.Extensions.Host.Discovery;
using RemoteDesk.Extensions.Host.Lifecycle;
using RemoteDesk.Extensions.Host.Registry;

namespace RemoteDesk.Extensions.Host;

public interface IExtensionHost : IAsyncDisposable
{
    IContributionRegistry Contributions { get; }

    ExtensionState GetState(ExtensionId extensionId);

    ValueTask<ExtensionId> LoadFromDirectoryAsync(string extensionDirectory, CancellationToken cancellationToken);

    ValueTask<WeakReference> UnloadAsync(ExtensionId extensionId, CancellationToken cancellationToken);

    ValueTask<bool> LoadIsolatedAsync(
        DiscoveredExtension discovered,
        Func<IExtensionContext, CancellationToken, ValueTask> invocation,
        CancellationToken cancellationToken);
}

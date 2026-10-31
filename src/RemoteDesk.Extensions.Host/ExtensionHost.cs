using RemoteDesk.Extensions.Abstractions;
using RemoteDesk.Extensions.Host.Discovery;
using RemoteDesk.Extensions.Host.Isolation;
using RemoteDesk.Extensions.Host.Lifecycle;
using RemoteDesk.Extensions.Host.Loading;
using RemoteDesk.Extensions.Host.Permissions;
using RemoteDesk.Extensions.Host.Registry;
using RemoteDesk.Infrastructure;

namespace RemoteDesk.Extensions.Host;

internal sealed class ExtensionHost(ContributionRegistry registry) : AsyncDisposableBase, IExtensionHost
{
    private readonly Dictionary<ExtensionId, LoadedExtensionHandle> _loaded = [];
    private readonly ExtensionLifecycleCoordinator _lifecycle = new();
    private readonly PermissionGate _permissions = new();

    public IContributionRegistry Contributions => registry;

    public ExtensionState GetState(ExtensionId extensionId) =>
        _lifecycle.GetState(extensionId);

    public async ValueTask<ExtensionId> LoadFromDirectoryAsync(
        string extensionDirectory,
        CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        var discovered = ExtensionFolderScanner.InspectDirectory(extensionDirectory);
        var context = PrepareLoadingContext(discovered.Manifest);
        var handle = ExtensionLoader.Load(discovered);
        await handle.LoadAsync(context, cancellationToken).ConfigureAwait(false);
        _loaded[discovered.Manifest.Id] = handle;
        _lifecycle.TransitionTo(discovered.Manifest.Id, ExtensionState.Active);
        return discovered.Manifest.Id;
    }

    public ValueTask<WeakReference> UnloadAsync(
        ExtensionId extensionId,
        CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        return UnloadCoreAsync(extensionId, cancellationToken);
    }

    public async ValueTask<bool> LoadIsolatedAsync(
        DiscoveredExtension discovered,
        Func<IExtensionContext, CancellationToken, ValueTask> invocation,
        CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(discovered);
        ArgumentNullException.ThrowIfNull(invocation);

        var context = PrepareLoadingContext(discovered.Manifest);
        var succeeded = await ExtensionFaultBoundary.TryExecuteAsync(
            ct => invocation(context, ct),
            cancellationToken).ConfigureAwait(false);
        CompleteIsolatedLoad(discovered.Manifest.Id, succeeded);
        return succeeded;
    }

    protected override async ValueTask DisposeManagedAsync()
    {
        foreach (var id in _loaded.Keys.ToList())
        {
            await UnloadCoreAsync(id, CancellationToken.None).ConfigureAwait(false);
        }
    }

    private async ValueTask<WeakReference> UnloadCoreAsync(
        ExtensionId extensionId,
        CancellationToken cancellationToken)
    {
        if (!_loaded.Remove(extensionId, out var handle))
        {
            throw new InvalidOperationException($"Extension {extensionId} is not loaded.");
        }

        _lifecycle.TransitionTo(extensionId, ExtensionState.Unloading);
        CleanupRegistrations(extensionId);
        WeakReference weakRef;
        await using (handle.ConfigureAwait(false))
        {
            weakRef = await ExtensionUnloader.PrepareUnloadAsync(handle, cancellationToken).ConfigureAwait(false);
        }

        _lifecycle.TransitionTo(extensionId, ExtensionState.Disabled);
        return weakRef;
    }

    private ExtensionContext PrepareLoadingContext(ExtensionManifest manifest)
    {
        _lifecycle.RegisterDiscovered(manifest.Id);
        _lifecycle.TransitionTo(manifest.Id, ExtensionState.Loading);
        _permissions.GrantDeclaredPermissions(manifest);
        return new ExtensionContext(manifest.Id, _permissions, registry);
    }

    private void CompleteIsolatedLoad(ExtensionId id, bool succeeded)
    {
        if (!succeeded)
        {
            CleanupRegistrations(id);
            _lifecycle.TransitionTo(id, ExtensionState.Faulted);
            return;
        }

        _lifecycle.TransitionTo(id, ExtensionState.Active);
    }

    private void CleanupRegistrations(ExtensionId id)
    {
        registry.RemoveAll(id);
        _permissions.RevokeAll(id);
    }
}

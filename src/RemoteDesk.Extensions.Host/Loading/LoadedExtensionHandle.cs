using System.Reflection;
using RemoteDesk.Extensions.Abstractions;
using RemoteDesk.Extensions.Host.Discovery;

namespace RemoteDesk.Extensions.Host.Loading;

internal sealed class LoadedExtensionHandle : IAsyncDisposable
{
    private readonly ExtensionLoadContext _loadContext;
    private readonly IExtension _instance;

    public LoadedExtensionHandle(DiscoveredExtension discovered)
    {
        ArgumentNullException.ThrowIfNull(discovered);
        Id = discovered.Manifest.Id;
        _loadContext = new ExtensionLoadContext(discovered.AssemblyPath);
        using var stream = File.OpenRead(discovered.AssemblyPath);
        var assembly = _loadContext.LoadFromStream(stream);
        _instance = CreateExtensionInstance(assembly, discovered.Manifest.EntryType);
    }

    public ExtensionId Id { get; }

    public ValueTask LoadAsync(IExtensionContext context, CancellationToken cancellationToken) =>
        _instance.LoadAsync(context, cancellationToken);

    public async ValueTask<WeakReference> PrepareUnloadAsync(CancellationToken cancellationToken)
    {
        var weakReference = new WeakReference(_loadContext, trackResurrection: true);
        await _instance.UnloadAsync(cancellationToken).ConfigureAwait(false);
        return weakReference;
    }

    public async ValueTask DisposeAsync()
    {
        await _instance.DisposeAsync().ConfigureAwait(false);
        _loadContext.Unload();
    }

    private static IExtension CreateExtensionInstance(Assembly assembly, string entryTypeName)
    {
        var type = assembly.GetType(entryTypeName, throwOnError: true)
            ?? throw new InvalidOperationException($"Entry type {entryTypeName} not found.");
        var created = Activator.CreateInstance(type, nonPublic: true);
        return created as IExtension
            ?? throw new InvalidOperationException($"Type {entryTypeName} does not implement IExtension.");
    }
}

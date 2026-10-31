using RemoteDesk.Extensions.Host.Discovery;

namespace RemoteDesk.Extensions.Host.Loading;

internal sealed class ExtensionLoader
{
    public static LoadedExtensionHandle Load(DiscoveredExtension discovered) =>
        new(discovered);
}

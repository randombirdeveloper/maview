using RemoteDesk.Extensions.Abstractions;

namespace RemoteDesk.Extensions.Host.Discovery;

public sealed record DiscoveredExtension(
    ExtensionManifest Manifest,
    string DirectoryPath,
    string AssemblyPath);

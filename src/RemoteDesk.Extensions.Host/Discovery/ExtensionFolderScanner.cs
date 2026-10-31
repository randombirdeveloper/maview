namespace RemoteDesk.Extensions.Host.Discovery;

internal sealed class ExtensionFolderScanner
{
    public static DiscoveredExtension InspectDirectory(string extensionDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extensionDirectory);
        var manifestPath = Path.Combine(extensionDirectory, "extension.json");
        var manifest = ManifestReader.ReadFromFile(manifestPath);
        var assemblyPath = Path.Combine(extensionDirectory, manifest.EntryAssembly);
        return new DiscoveredExtension(manifest, extensionDirectory, assemblyPath);
    }
}

using RemoteDesk.Extensions.Abstractions;
using RemoteDesk.Extensions.Host;
using RemoteDesk.Extensions.Host.Lifecycle;

namespace RemoteDesk.Desktop.Infrastructure;

internal sealed class ExtensionCatalogBootstrapper(IExtensionHost extensionHost)
{
    private static readonly (string Id, string Folder, string DisplayName)[] FirstPartyCatalog =
    [
        ("remotedesk.chat", "RemoteDesk.Extension.Chat", "Maview Encrypted Chat"),
        ("remotedesk.filetransfer", "RemoteDesk.Extension.FileTransfer", "Maview Secure File Transfer")
    ];

    public static IReadOnlyList<(ExtensionId Id, string Folder, string DisplayName)> Catalog =>
        FirstPartyCatalog
            .Select(item => (new ExtensionId(item.Id), item.Folder, item.DisplayName))
            .ToList();

    public async Task EnsureLoadedAsync(CancellationToken cancellationToken)
    {
        foreach (var entry in Catalog)
        {
            if (extensionHost.GetState(entry.Id) == ExtensionState.Active)
            {
                continue;
            }

            var folderPath = ResolveExtensionFolder(entry.Folder);
            if (folderPath is not null)
            {
                await extensionHost.LoadFromDirectoryAsync(folderPath, cancellationToken).ConfigureAwait(true);
            }
        }
    }

    public ExtensionState GetState(ExtensionId extensionId) =>
        extensionHost.GetState(extensionId);

    public async Task ToggleExtensionAsync(ExtensionId extensionId, string folderName, CancellationToken cancellationToken)
    {
        if (extensionHost.GetState(extensionId) == ExtensionState.Active)
        {
            await extensionHost.UnloadAsync(extensionId, cancellationToken).ConfigureAwait(true);
            return;
        }

        var folderPath = ResolveExtensionFolder(folderName);
        if (folderPath is not null)
        {
            await extensionHost.LoadFromDirectoryAsync(folderPath, cancellationToken).ConfigureAwait(true);
        }
    }

    private static string? ResolveExtensionFolder(string projectFolder)
    {
        var bundled = Path.Combine(AppContext.BaseDirectory, "extensions", projectFolder);
        if (File.Exists(Path.Combine(bundled, "extension.json")))
        {
            return bundled;
        }

        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null && !File.Exists(Path.Combine(current.FullName, "RemoteDesk.sln")))
        {
            current = current.Parent;
        }

        if (current is null)
        {
            return null;
        }

        var debugOut = Path.Combine(current.FullName, "extensions", projectFolder, "bin", "Debug", "net10.0");
        return File.Exists(Path.Combine(debugOut, "extension.json")) ? debugOut : null;
    }
}

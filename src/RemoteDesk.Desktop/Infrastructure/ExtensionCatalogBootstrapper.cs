using RemoteDesk.Domain;
using RemoteDesk.Extensions.Abstractions;
using RemoteDesk.Extensions.Host;
using RemoteDesk.Extensions.Host.Lifecycle;
using RemoteDesk.Extensions.Host.Registry;
using RemoteDesk.Localization.Keys;

namespace RemoteDesk.Desktop.Infrastructure;

internal sealed class ExtensionCatalogBootstrapper(
    IExtensionHost extensionHost,
    IContributionRegistry contributions)
{
    private static readonly (string Id, string Folder, LocaleKey TitleKey)[] FirstPartyCatalog =
    [
        ("remotedesk.chat", "RemoteDesk.Extension.Chat", SecurityKeys.ExtensionChatTitle),
        ("remotedesk.filetransfer", "RemoteDesk.Extension.FileTransfer", SecurityKeys.ExtensionFileTransferTitle)
    ];

    public static IReadOnlyList<(ExtensionId Id, string Folder, LocaleKey TitleKey)> Catalog =>
        FirstPartyCatalog
            .Select(item => (new ExtensionId(item.Id), item.Folder, item.TitleKey))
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

    public bool HasActivePanel(ExtensionId extensionId) =>
        GetState(extensionId) == ExtensionState.Active &&
        contributions.SessionPanels.Any(p => p.OwnerId == extensionId);

    public bool HasActiveChannel(ExtensionId extensionId) =>
        GetState(extensionId) == ExtensionState.Active &&
        contributions.SessionChannels.Any(c => c.OwnerId == extensionId);

    public bool HasActiveMenu(ExtensionId extensionId) =>
        GetState(extensionId) == ExtensionState.Active &&
        contributions.Menus.Any(m => m.OwnerId == extensionId);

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

namespace RemoteDesk.Extensions.Abstractions;

public sealed record ExtensionManifest(
    ExtensionId Id,
    string Version,
    string MinHostVersion,
    string EntryAssembly,
    string EntryType,
    IReadOnlyList<ExtensionPermission> Permissions,
    IReadOnlyList<ExtensionId> Dependencies);

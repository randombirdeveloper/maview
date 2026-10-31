---
name: extensions
description: Plug-and-play extension system for RemoteDesk where extensions load and unload at runtime and free their memory. Use when creating an extension, changing the extension host, defining contracts, manifests, permissions, contribution points, or verifying unload behavior.
---

# Extension System

Optional features are extensions. They can be installed, enabled, disabled, and removed while the app runs. A disabled or unloaded extension must not occupy RAM.

Examples: file transfer, chat, clipboard sync, session recording, extra palettes, extra languages, wake-on-LAN.

## 1. Core rules

- Extensions reference only `RemoteDesk.Extensions.Abstractions`. Never the host, never other extensions directly.
- Each extension loads in its own collectible `AssemblyLoadContext`.
- Extensions are lazy. They load on first use or when enabled, not at startup.
- Unload is a first-class operation, tested for real memory release.
- A crashing extension never crashes the host.
- Extensions declare permissions. Undeclared capabilities are denied.

## 2. Layout

```
RemoteDesk.Extensions.Abstractions/
  IExtension.cs
  IExtensionContext.cs
  ExtensionManifest.cs
  ExtensionId.cs
  ExtensionPermission.cs
  Contributions/IMenuContribution.cs
  Contributions/ISessionPanelContribution.cs
  Contributions/IPrimaryPaletteContribution.cs
  Contributions/ILocaleContribution.cs

RemoteDesk.Extensions.Host/
  IExtensionHost.cs
  ExtensionHost.cs
  Discovery/ExtensionFolderScanner.cs
  Discovery/ManifestReader.cs
  Loading/ExtensionLoadContext.cs
  Loading/ExtensionLoader.cs
  Loading/ExtensionUnloader.cs
  Lifecycle/ExtensionState.cs
  Lifecycle/ExtensionLifecycleCoordinator.cs
  Permissions/PermissionGate.cs
  Permissions/PermissionStore.cs
  Registry/ContributionRegistry.cs
  Isolation/ExtensionFaultBoundary.cs
```

## 3. Contracts

```csharp
namespace RemoteDesk.Extensions.Abstractions;

public interface IExtension : IAsyncDisposable
{
    ExtensionManifest Manifest { get; }

    ValueTask LoadAsync(IExtensionContext context, CancellationToken cancellationToken);

    ValueTask UnloadAsync(CancellationToken cancellationToken);
}
```

`ExtensionBase` in the abstractions project implements lifecycle, subscription cleanup, and registration bookkeeping. Concrete extensions derive from it and override `OnLoadAsync` and `OnUnloadAsync`.

```csharp
namespace RemoteDesk.Extensions.Abstractions;

public sealed record ExtensionManifest(
    ExtensionId Id,
    string Version,
    string MinHostVersion,
    string EntryAssembly,
    string EntryType,
    IReadOnlyList<ExtensionPermission> Permissions,
    IReadOnlyList<ExtensionId> Dependencies);
```

`extension.json` next to the assembly:
```json
{
  "id": "remotedesk.chat",
  "version": "1.0.0",
  "minHostVersion": "1.0.0",
  "entryAssembly": "RemoteDesk.Extension.Chat.dll",
  "entryType": "RemoteDesk.Extension.Chat.ChatExtension",
  "permissions": ["session.channel", "ui.session-panel"],
  "dependencies": []
}
```

Display names and descriptions come from the extension's own locale files, never from the manifest text.

## 4. Contribution points

Extensions add behavior only through registered contributions. The host owns the registry and removes every contribution on unload.

| Contribution | Adds |
|---|---|
| `IMenuContribution` | Menu entries |
| `ISessionPanelContribution` | Panels inside a session window |
| `IPrimaryPaletteContribution` | New accent palettes |
| `ILocaleContribution` | Locale bundles for new languages or strings |
| `ISessionChannelContribution` | Additional data channels (file transfer, chat) |

Contribution objects are tracked by the registry with an owner `ExtensionId`. Unload removes everything with that owner in one call.

## 5. Loading and unloading

```csharp
namespace RemoteDesk.Extensions.Host.Loading;

internal sealed class ExtensionLoadContext(string assemblyPath)
    : AssemblyLoadContext($"ext-{Path.GetFileNameWithoutExtension(assemblyPath)}", isCollectible: true)
{
    private readonly AssemblyDependencyResolver _resolver = new(assemblyPath);

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        var path = _resolver.ResolveAssemblyToPath(assemblyName);
        return path is null ? null : LoadFromAssemblyPath(path);
    }
}
```

Shared contracts (`Extensions.Abstractions`) must resolve to the host's copy so types match across the boundary. Everything else resolves inside the extension context.

Unload sequence:
1. Call `UnloadAsync` on the extension.
2. Remove all contributions by owner id.
3. Dispose the extension instance, cancel its token sources.
4. Drop every host reference (dictionary entries, delegates, event handlers).
5. Call `AssemblyLoadContext.Unload()`.
6. Hold only a `WeakReference` to the context for verification.
7. Remove its locale bundles and theme palettes.

Pitfalls that block unload (all forbidden in extensions): threads still running, static fields in host types referencing extension types, timers, `Task` continuations, event handlers on host objects, `ThreadLocal`, types registered with host serializers, and `GCHandle` pins.

## 6. State and lifecycle

```
Discovered -> Validated -> Disabled <-> Loading -> Active -> Unloading -> Disabled
                                           \-> Faulted
```

`ExtensionLifecycleCoordinator` owns transitions. Illegal transitions throw. State is persisted so the user's enabled set survives restarts, but only enabled extensions load, and lazy ones load on first use.

## 7. Permissions

| Permission | Grants |
|---|---|
| `session.channel` | Open an auxiliary data channel in a session |
| `ui.session-panel` | Add UI to the session window |
| `fs.read` | Read user-selected files |
| `fs.write` | Write to a user-selected folder |
| `clipboard` | Clipboard access during a session |
| `network` | Outbound network beyond the session |

Permissions are shown to the user in a localized prompt when the extension is enabled. `PermissionGate` checks at every call. Denied calls throw `PermissionDeniedException`.
Extensions can never disable the consent gate, the session indicator, or the audit log.

## 8. Fault isolation

`ExtensionFaultBoundary` wraps every call into an extension. On exception it logs, marks the extension `Faulted`, unloads it, and notifies the user with a localized message. The host continues.

## 9. Versioning

- Abstractions follow semantic versioning. Breaking changes bump the major version.
- Host checks `minHostVersion` and refuses incompatible extensions with a localized message.
- Deprecated contract members stay for one major version.

## 10. Creating a new extension

1. Create `extensions/RemoteDesk.Extension.<Name>` referencing only Abstractions.
2. Add `extension.json`.
3. Add `locales/en` and `locales/tr` folders.
4. Derive from `ExtensionBase`.
5. Register contributions in `OnLoadAsync`, release in `OnUnloadAsync`.
6. Add the extension to the contract test fixtures.
7. Add a leak test entry.
8. Update `MEMORY.md` Module Map.

## 11. Tests

Contract tests run against every extension. Leak tests prove unload frees the context. Fault tests prove the host survives a throwing extension. Permission tests prove denial. See `skills/testing/SKILL.md`.

## 12. Review checklist

- [ ] References Abstractions only.
- [ ] All contributions registered through the registry.
- [ ] No static state, no running threads after unload.
- [ ] Text through i18n, colors through tokens.
- [ ] Permissions minimal and declared.
- [ ] Leak and contract tests added.

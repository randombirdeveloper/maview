# MEMORY.md

Single source of truth for project state. Agents read this file before every task and update it after every change.
Purpose: avoid re-reading the repository, save token and context limits, keep decisions durable.

Rules for this file:
- Read it first. Always.
- Update it in the same commit as the code change.
- Keep it under 300 lines. When Change Log exceeds 120 entries, move the oldest into `memory/archive/YYYY-MM.md` and leave a one-line pointer.
- Write facts, not prose. Short lines. No comments in code blocks.
- Never paste source code here. Point to file paths.

## 1. Project State

| Field | Value |
|---|---|
| Name | Maview |
| Phase | Desktop Ready |
| Runtime | .NET 10, C# 14 |
| UI | Avalonia UI |
| Languages shipped | en, tr |
| Default theme | Dark Gray background, Red primary |
| Backend | Go 1.25 signaling and ciphertext relay |
| Last updated | 2026-11-01 |
| Last commit | f596d31 |

## 2. Module Map

Use this map to open only the files you need.

| Module | Purpose | Key public contracts | Status |
|---|---|---|---|
| RemoteDesk.Domain | Entities, value objects, domain events | SessionId, SessionRecord, PeerIdentity, ThumbnailRef, LocaleKey | implemented |
| RemoteDesk.Application | Use cases, ports | SessionHandlerBase, IStartSessionHandler, ISessionRepository, ConsentDeniedException, InvalidPairingCodeException, SelfConnectionException | implemented |
| RemoteDesk.Infrastructure | SQLite, file storage, clock | DisposableBase, AsyncDisposableBase, SqliteSessionRepository | implemented |
| RemoteDesk.Capture | Screen capture, frame pooling | IFrameSource, DesktopScreenFrameSource, SimulatedDesktopFrameSource, FramePool, FrameLease, FrameGeometry, CaptureResolutionProfile, ScreenCaptureSurface, Win32ScreenCapturePInvoke | implemented |
| RemoteDesk.Input | Mouse and keyboard injection | IInputInjector, InputEvent, InputActionKind, Win32DesktopInputDispatcher, Win32KeyboardMapper, SendInputNative, SendInputHardwareDispatcher, InputEventCodec, CursorShapeKind, RemoteCursorState, SpecialKeyAction, Win32CursorCapture, CursorStateCodec | implemented |
| RemoteDesk.Transport | Encrypted channels, signaling client | ISecureChannel, ISignalingClient, TcpPeerTransportNode, PacketFrameCodec, SessionTelemetryTracker | implemented |
| RemoteDesk.Security | Consent, pairing, audit log | IConsentGate, IAuditLog, ISessionIndicator, UnattendedAccessPolicy, PairingCode, PairingCodeGenerator, PairingCodeValidator, PairingCodeParser, SessionPairingGuard | implemented |
| RemoteDesk.Sessions | History, thumbnails, listing | ISessionCatalog, IThumbnailStore, BoundedThumbnailCache, SessionTitleFormatter, RetentionSweeper | implemented |
| RemoteDesk.Localization | i18n engine | ILocalizer, ILocaleCatalog, ILocalizationService, ICultureFormatter | implemented |
| RemoteDesk.Theming | Theme engine | IThemeService, ThemeDefinition, IBackgroundScheme, IPrimaryPalette | implemented |
| RemoteDesk.Extensions.Abstractions | Extension contracts | IExtension, ExtensionBase, ExtensionManifest, IExtensionContext | implemented |
| RemoteDesk.Extensions.Host | Loader, unloader | IExtensionHost, IContributionRegistry, PermissionDeniedException | implemented |
| RemoteDesk.Desktop | Views, view models, composition root | MainWindow, ActiveSessionController, ActiveSessionBanner, ActiveSessionWidgetWindow, LiveFrameCanvasRenderer, AvaloniaKeyMapper, SessionTransportCoordinator, WindowTrayCoordinator, PeerIdentityResolver, LiveSessionStagePanel, LiveSessionFloatingBar, LiveStagePointerCoordinator, SecurityWorkspacePanel, UserPreferencesStore, LiveSessionActionMenu, SessionActionCoordinator, SessionLifecycleCoordinator | implemented |
| backend | Signaling and relay in Go | Server, PeerRegistry, PairingStore, Hub, CiphertextRelay | implemented |

## 3. Architecture Decisions

| ID | Date | Decision | Reason |
|---|---|---|---|
| ADR-001 | 2026-10-31 | .NET 10 and C# 14 | Current LTS, latest language features |
| ADR-002 | 2026-10-31 | Avalonia UI | Cross-platform desktop with a theming resource system |
| ADR-003 | 2026-10-31 | Extensions load in collectible AssemblyLoadContext | Real unload frees memory |
| ADR-004 | 2026-10-31 | Locale data in JSON files per module per language | Adding a language needs no code change |
| ADR-005 | 2026-10-31 | Theme = background scheme + primary palette | Independent choice of mode and accent color |
| ADR-006 | 2026-10-31 | Sessions keyed by SessionId (GUID v7), thumbnails stored under that id | Prevents mixing sessions and images |
| ADR-007 | 2026-10-31 | Go 1.25 signaling and ciphertext relay with direct P2P ECDH fallback | Supports both local peer-to-peer and remote NAT traversal |
| ADR-008 | 2026-11-01 | Win32 SendInput hardware injection, transport input packet loop, and full-screen stage | Replaces synthetic message posting with OS hardware input simulation, connects transport input transmission, and adds borderless full-screen with floating toolbar |
| ADR-009 | 2026-11-01 | Dynamic aspect-preserving resolution capture, GDI CAPTUREBLT surface reuse, Win32 native cursor shape synchronization, and hardware special action dispatch | Eliminates fixed 720p scaling blur, captures layered windows, delivers zero-delay native cursor rendering, and adds Ctrl+Alt+Del / Win+D / Win+L / Alt+Tab shortcuts |

## 4. Conventions Learned

- Central packages pinned in `Directory.Packages.props`: Roslynator.Analyzers 4.13.1, Meziantou.Analyzer 2.0.189, IDisposableAnalyzers 4.0.8, Microsoft.Data.Sqlite 10.0.14, Microsoft.Extensions.DependencyInjection 10.0.14, Avalonia 11.2.3, xunit.v3 1.1.0, Shouldly 4.3.0, NSubstitute 5.3.0, NetArchTest.Rules 1.3.2.
- `GenerateDocumentationFile` is enabled in `Directory.Build.props` so `IDE0005` executes during `dotnet build`.
- Change notifications in `ILocalizationService` and `IThemeService` use `IDisposable Subscribe(...)` tokens for deterministic cleanup with `SubscriptionBag`.
- `ContributionRegistry` stores value snapshots keyed by `ExtensionId` so host registries never retain references to types inside collectible `AssemblyLoadContext` instances.
- `BoundedThumbnailCache` constructs and owns `DecodedThumbnailItem` instances internally via `CacheThumbnail` and disposes evicted items deterministically.
- `FramePool` and `FrameLease` use `SharedFrameBuffer` reference counting (`Share()`/`Dispose()`) to return buffers to `ArrayPool<byte>.Shared` with `clearArray: true` when the last lease is disposed.

## 5. Open Tasks

| ID | Priority | Task | Owner |
|---|---|---|---|
| none | | | |

## 6. Known Issues and Leak Watchlist

| ID | Area | Description | Status |
|---|---|---|---|
| none | | | |

## 7. Change Log

Newest first. One entry per commit.

| Date | Commit | Type | Summary | Files or modules touched |
|---|---|---|---|---|
| 2026-11-01 | f596d31 | feat | Add in-app screenshot generator and capture high-resolution desktop UI showcases | RemoteDesk.Desktop, README.md, docs/screenshots/ |
| 2026-11-01 | 9234582 | docs | Enhance README.md with visual showcase, tech stack, modular architecture, and quick start guide | README.md, docs/ |
| 2026-11-01 | f99973d | docs | Add README.md | README.md |
| 2026-11-01 | 0cd4e2c | fix | Wrap session action menu and floating bar, use compact chip labels, and stack stage header below 1180px to eliminate layout overflow | RemoteDesk.Desktop |
| 2026-11-01 | 12740ca | feat | Add dynamic resolution capture, CAPTUREBLT surface caching, Win32 native cursor shape sync, and hardware special action toolbar | RemoteDesk.Capture, RemoteDesk.Input, RemoteDesk.Transport, RemoteDesk.Desktop, locales/, tests/ |
| 2026-11-01 | 55ba886 | feat | Add Win32 SendInput hardware injection, transport input packet loop, full-screen stage toggle, and floating control bar | RemoteDesk.Input, RemoteDesk.Transport, RemoteDesk.Desktop, locales/, tests/ |
| 2026-11-01 | 1d9a254 | feat | Add accessible automation names for icon buttons and navigation elements | RemoteDesk.Desktop |
| 2026-11-01 | 61ce793 | fix | Harden SQLite repository with WAL mode, busy timeout, reverse-chronological order, and coalesce upsert | RemoteDesk.Infrastructure |
| 2026-11-01 | 6bf68b1 | feat | Add WebSocket signaling client with TLS 1.3 support, envelope DTO, and tests | RemoteDesk.Transport, RemoteDesk.Leak.Tests |
| 2026-11-01 | 69c3da2 | feat | Add WebSocket signaling, TLS 1.3, ciphertext relay bridge, and full Go test suite | backend/ |
| 2026-11-01 | 40166cc | fix | Add directional HKDF AES-GCM session encryption, frame sequence validation, and codec bounds | RemoteDesk.Transport, RemoteDesk.Leak.Tests |
| 2026-11-01 | bb25358 | fix | Harden security, stateless session handler, concurrent audit log, and secret masking | RemoteDesk.Application, RemoteDesk.Security, RemoteDesk.Domain, RemoteDesk.Transport, tests/ |
| 2026-11-01 | d72610b | fix | Remove synthetic demo session seeding, pre-seeded trusted peers, and disable autostart by default | RemoteDesk.Desktop, RemoteDesk.Leak.Tests, scripts/ |
| 2026-11-01 | 4fe3ace | fix | Preserve embedded spaces in multi-character TextInput while ignoring standalone Spacebar TextInput, and add empty WorkerW overload and tests | RemoteDesk.Input, RemoteDesk.Desktop, RemoteDesk.Leak.Tests |
| 2026-11-01 | 4fe3ace | fix | Ignore Space (0x20) in OnViewportTextInput to prevent double-injection and skip empty WorkerW desktop overlays in IsCandidateWindowAtPoint | RemoteDesk.Input, RemoteDesk.Desktop, RemoteDesk.Leak.Tests |
| 2026-11-01 | 28cdddc | fix | Remove US-OEM fallback in ResolveCharacterCode, dispatch WM_KEYDOWN+WM_CHAR for Space without repeat flag, clear AltGr Ctrl latch, and re-activate clicked controls | RemoteDesk.Input, RemoteDesk.Desktop, RemoteDesk.Leak.Tests |
| 2026-11-01 | 675886a | fix | Defer printable KeyDown to TextInput, send WM_KEYDOWN+WM_CHAR for Enter/Tab/Back, guard desktop/shell Z-order, dispatch non-client/double-click/mouse-activate messages, and align DPI screen bounds | RemoteDesk.Capture, RemoteDesk.Input, RemoteDesk.Desktop, RemoteDesk.Leak.Tests |
| 2026-11-01 | d35944c | fix | Fix primary excluded window Z-order retention, PointerMove focus preservation, WM_CHAR/TranslateMessage duplication, shifted/Turkish/Ctrl key dispatch, duplicate in-window banner, and widget drag pinning | RemoteDesk.Input, RemoteDesk.Desktop, RemoteDesk.Leak.Tests |
| 2026-11-01 | 6e63271 | feat | Add OS-level bottom-right floating ActiveSessionWidgetWindow, separate full-page Session Control workspace tab, 16:9 letterbox coordinate mapping, and Win32 target control focus/numpad/OEM key injection | RemoteDesk.Capture, RemoteDesk.Input, RemoteDesk.Desktop, locales/, RemoteDesk.Leak.Tests |
| 2026-11-01 | 72e0075 | fix | Fix ChildWindowFromPointEx x64 ABI signature, Avalonia-to-Win32 VK/WM_CHAR key mapping, non-client titlebar syscommands & Z-order promotion, dirty-row overlay restore, and IFrameSource exclusion encapsulation | RemoteDesk.Capture, RemoteDesk.Input, RemoteDesk.Desktop, RemoteDesk.Leak.Tests |
| 2026-11-01 | 7bfaa47 | feat | Add TeamViewer-style bottom-right connected peer widget, 1280x720 HD live remote stage with self-capture exclusion, 0ms local cursor/drag overlay, and Win32 background window mouse/drag/wheel/key input dispatch | RemoteDesk.Capture, RemoteDesk.Input, RemoteDesk.Desktop, RemoteDesk.Localization, locales/, RemoteDesk.Leak.Tests |
| 2026-10-31 | c1f8335 | fix | Fix High-DPI physical screen capture bounds, chat drawer label/session state bugs, live stage feedback re-localization, seeder thumbnail opt-out guard, autostart manifest persistence, and system tray/window icon coordinator | RemoteDesk.Capture, RemoteDesk.Desktop, RemoteDesk.Leak.Tests |
| 2026-10-31 | 2037322 | fix | Replace open SVG icons with closed 2D filled contours, add Win32 GDI screen capture, fix 1050px responsive layouts and chat drawer, and wire extension contributions and settings | RemoteDesk.Capture, RemoteDesk.Desktop, RemoteDesk.Localization, locales/, RemoteDesk.Leak.Tests |
| 2026-10-31 | 64bef0b | fix | Fix compact rail alignment, responsive breakpoints, persistent P2P channels, localized audit/extensions, keyboard/clipboard sync, and pointer coordinate mapping | RemoteDesk.Desktop, RemoteDesk.Security, RemoteDesk.Localization, locales/, RemoteDesk.Domain.Tests, RemoteDesk.Leak.Tests |
| 2026-10-31 | 09a9ab1 | feat | Fix responsive layouts, live session promotion, pairing/reconnect/consent bugs, P2P transport wiring, session search, and trusted peer revocation | RemoteDesk.Desktop, RemoteDesk.Security, RemoteDesk.Capture, RemoteDesk.Domain.Tests, backend/ |
| 2026-10-31 | 03843ff | fix | Copy local .NET 10 host and shared runtime into build/ so RemoteDesk.Desktop.exe launches GUI without system-wide .NET 10 | RemoteDesk.Desktop |
| 2026-10-31 | a2ca579 | fix | Fix locale directory resolution when extension locales exist in output dir and preserve self-contained runtimeconfig in build/ | RemoteDesk.Desktop |
| 2026-10-31 | 541133b | feat | Wire pairing code validation, configurable passwordless policy, framed transport, live telemetry, and connection status banners into desktop shell | RemoteDesk.Desktop, RemoteDesk.Leak.Tests |
| 2026-10-31 | 7777792 | feat | Add Go 1.25 signaling and ciphertext relay backend with distroless Dockerfile and dev Compose | backend/, docker/compose.dev.yml |
| 2026-10-31 | 42203ee | feat | Add ECDH+AES-GCM TCP peer transport node, packet framing codec, signaling client, and live telemetry tracker | RemoteDesk.Transport, RemoteDesk.Leak.Tests |
| 2026-10-31 | 8f617db | feat | Add configurable pairing code guard, self-connection protection, and extended audit actions | RemoteDesk.Application, RemoteDesk.Security, RemoteDesk.Localization, locales/, RemoteDesk.Domain.Tests |
| 2026-10-31 | 3a8a68a | feat | Wire all core modules into desktop shell with live session stage, SQLite history thumbnails, security/extension center, and persistent preferences | RemoteDesk.Desktop, RemoteDesk.Capture, RemoteDesk.Security, RemoteDesk.Sessions, RemoteDesk.Localization, locales/, RemoteDesk.Leak.Tests |
| 2026-10-31 | 795a98f | feat | Replace studio button text with icon-only palette button and remove top header TLS status badge | RemoteDesk.Desktop |
| 2026-10-31 | ecdd52c | feat | Add flag-based language dropdown, live Color Palette Studio modal, and categorized system/performance/security settings | RemoteDesk.Desktop, RemoteDesk.Theming, RemoteDesk.Localization, locales/, RemoteDesk.Theming.Tests |
| 2026-10-31 | c72ca15 | feat | Rebrand application to Maview and add identity card with copyable ID, show/hide password, and interactive session history | RemoteDesk.Desktop, RemoteDesk.Localization, locales/ |
| 2026-10-31 | 5a37698 | feat | Add sleek sidebar navigation, Lucide SVG vector icons, custom modal overlay, styled checkboxes, and text inputs | RemoteDesk.Desktop, RemoteDesk.Localization, locales/ |
| 2026-10-31 | d2a5fa8 | feat | Add runnable WinExe desktop shell and automatic output copy to root build/ folder | RemoteDesk.Desktop, Directory.Packages.props, .gitignore, RemoteDesk.Architecture.Tests |
| 2026-10-31 | ae1b9b9 | chore | Add dotnet.cmd wrapper so cmd.exe resolves local .NET 10 SDK ahead of system .NET 8 | dotnet.cmd |
| 2026-10-31 | 88ad756 | feat | Implement capture frame pool, guarded input injector, loopback secure channel, and desktop MVVM view models | RemoteDesk.Capture, RemoteDesk.Input, RemoteDesk.Transport, RemoteDesk.Desktop, RemoteDesk.Leak.Tests |
| 2026-10-31 | 020b73b | feat | Implement consent gate, single-use pairing codes, session indicator, audit log, and start session handler | RemoteDesk.Application, RemoteDesk.Security, RemoteDesk.Domain.Tests |
| 2026-10-31 | e6079a0 | feat | Implement session catalog, SHA-256 verified thumbnail store, bounded cache, and SQLite repository | RemoteDesk.Application, RemoteDesk.Infrastructure, RemoteDesk.Sessions, RemoteDesk.Sessions.Tests, RemoteDesk.Leak.Tests |
| 2026-10-31 | 8b08a56 | feat | Implement collectible extension host, first-party extensions, and unload leak tests | RemoteDesk.Extensions.Abstractions, RemoteDesk.Extensions.Host, extensions/, RemoteDesk.Extensions.Tests, RemoteDesk.Leak.Tests |
| 2026-10-31 | 712bdcb | theme | Implement theming engine with 4 schemes, 5 palettes, and WCAG contrast validation | RemoteDesk.Theming, RemoteDesk.Theming.Tests |
| 2026-10-31 | bc80b93 | feat | Implement Localization module with en and tr catalogs and parity tests | RemoteDesk.Localization, locales/, RemoteDesk.Localization.Tests |
| 2026-10-31 | c3c78ac | feat | Implement core domain entities, value objects, and disposable bases | RemoteDesk.Domain, RemoteDesk.Infrastructure, RemoteDesk.Domain.Tests, RemoteDesk.Leak.Tests |
| 2026-10-31 | 9855315 | chore | Create solution, build props, analyzers, architecture tests, and pre-commit hook | RemoteDesk.sln, Directory.Build.props, Directory.Packages.props, .editorconfig, src/, tests/ |
| 2026-10-31 | 114d2f1 | docs | Add AGENT.md, SKILL.md, MEMORY.md and skill set | root, skills/, scripts/ |

Entry template:

```
| YYYY-MM-DD | <short hash> | feat/fix/refactor/test/docs/chore | one line summary | module names or paths |
```

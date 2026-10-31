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
| Name | RemoteDesk (placeholder) |
| Phase | Bootstrap |
| Runtime | .NET 10, C# 14 |
| UI | Avalonia UI |
| Languages shipped | en, tr |
| Default theme | Dark Gray background, Red primary |
| Backend | Not started (Go, when needed) |
| Last updated | 2026-10-31 |
| Last commit | none yet |

## 2. Module Map

Use this map to open only the files you need.

| Module | Purpose | Key public contracts | Status |
|---|---|---|---|
| RemoteDesk.Domain | Entities, value objects, domain events | SessionId, SessionRecord, PeerIdentity | planned |
| RemoteDesk.Application | Use cases, ports | IStartSessionHandler, ISessionRepository | planned |
| RemoteDesk.Infrastructure | SQLite, file storage, clock | SqliteSessionRepository | planned |
| RemoteDesk.Capture | Screen capture, frame pooling | IFrameSource, FramePool | planned |
| RemoteDesk.Input | Mouse and keyboard injection | IInputInjector | planned |
| RemoteDesk.Transport | Encrypted channels, signaling client | ISecureChannel | planned |
| RemoteDesk.Security | Consent, pairing, audit log | IConsentGate, IAuditLog | planned |
| RemoteDesk.Sessions | History, thumbnails, listing | ISessionCatalog, IThumbnailStore | planned |
| RemoteDesk.Localization | i18n engine | ILocalizer, ILocaleCatalog | planned |
| RemoteDesk.Theming | Theme engine | IThemeService, ThemeDefinition | planned |
| RemoteDesk.Extensions.Abstractions | Extension contracts | IExtension, ExtensionManifest | planned |
| RemoteDesk.Extensions.Host | Loader, unloader | IExtensionHost | planned |
| RemoteDesk.Desktop | Views, view models, composition root | App | planned |
| backend | Signaling and relay in Go | none | not started |

## 3. Architecture Decisions

| ID | Date | Decision | Reason |
|---|---|---|---|
| ADR-001 | 2026-10-31 | .NET 10 and C# 14 | Current LTS, latest language features |
| ADR-002 | 2026-10-31 | Avalonia UI | Cross-platform desktop with a theming resource system |
| ADR-003 | 2026-10-31 | Extensions load in collectible AssemblyLoadContext | Real unload frees memory |
| ADR-004 | 2026-10-31 | Locale data in JSON files per module per language | Adding a language needs no code change |
| ADR-005 | 2026-10-31 | Theme = background scheme + primary palette | Independent choice of mode and accent color |
| ADR-006 | 2026-10-31 | Sessions keyed by SessionId (GUID v7), thumbnails stored under that id | Prevents mixing sessions and images |

## 4. Conventions Learned

- Add entries here when a non-obvious rule is discovered during work.

## 5. Open Tasks

| ID | Priority | Task | Owner |
|---|---|---|---|
| T-001 | High | Create solution, Directory.Build.props, analyzers, .editorconfig | unassigned |
| T-002 | High | Install scripts/check-rules.sh as pre-commit hook | unassigned |
| T-003 | High | Implement Localization module with en and tr catalogs | unassigned |
| T-004 | High | Implement Theming module with background schemes and palettes | unassigned |
| T-005 | Medium | Implement Extensions.Host with collectible contexts | unassigned |
| T-006 | Medium | Implement Sessions catalog and thumbnail store | unassigned |
| T-007 | Medium | Implement consent gate and audit log | unassigned |

## 6. Known Issues and Leak Watchlist

| ID | Area | Description | Status |
|---|---|---|---|
| none | | | |

## 7. Change Log

Newest first. One entry per commit.

| Date | Commit | Type | Summary | Files or modules touched |
|---|---|---|---|---|
| 2026-10-31 | pending | docs | Add AGENT.md, SKILL.md, MEMORY.md and skill set | root, skills/ |

Entry template:

```
| YYYY-MM-DD | <short hash> | feat/fix/refactor/test/docs/chore | one line summary | module names or paths |
```

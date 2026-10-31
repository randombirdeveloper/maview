# AGENT.md

Operating contract for every AI agent and human contributor working on this repository.
Read this file completely before touching any code. Read `MEMORY.md` immediately after.

## 1. Mission

Build a legal, consent-based remote desktop application in the same product category as TeamViewer and AnyDesk.
The product lets a user view and control another machine only after explicit, visible, revocable consent from the person at that machine.
Session history is kept per session, with a thumbnail captured from that exact session, and sessions are never mixed up in the list.

Working project name: `RemoteDesk` (placeholder, used as the root namespace until renamed in `MEMORY.md`).

## 2. Mandatory Protocol (non-negotiable)

Every task follows this exact sequence. Skipping a step is a defect.

1. Open `MEMORY.md` first. Use its Module Map to decide which files to open.
2. Do not scan the whole repository. Open only files the Module Map points to. This saves token and context limits.
3. Load the matching skill from `SKILL.md` before writing code in that area.
4. Implement the change in small, separate classes.
5. Write or update tests for the change.
6. Build with warnings as errors and run the full test suite.
7. Update `MEMORY.md` (Change Log, Module Map if structure changed, Open Tasks).
8. Commit. Every change ends with a commit. `MEMORY.md` is part of the same commit.

If a task cannot be committed because build or tests fail, fix them first. Never leave the working tree dirty at the end of a task.

## 3. Technology Stack

| Area | Choice |
|---|---|
| Language | C# 14 |
| Runtime | .NET 10 (LTS) |
| Desktop UI | Avalonia UI (cross-platform), MVVM |
| Transport | TLS 1.3 over WebSocket for signaling, QUIC or relayed TCP for media |
| Local storage | SQLite via Microsoft.Data.Sqlite, files for thumbnails |
| Backend (only when needed) | Go 1.25+ |
| Containers (only when needed) | Docker, multi-stage builds, Compose for local development |
| Tests | xUnit, NSubstitute, Shouldly, Testcontainers, NetArchTest |
| Analyzers | Roslynator, .NET analyzers at `AnalysisMode=All`, Meziantou.Analyzer |

Any change to this table requires an ADR entry in `MEMORY.md`.

## 4. Hard Rules

### 4.1 Code shape
- No comments anywhere. This includes `//`, `/* */`, XML doc comments, `TODO`, `FIXME`, and commented-out code. Names and structure carry the meaning. Pending work goes to `MEMORY.md` Open Tasks.
- No file longer than 300 lines. Split by responsibility into modules before reaching the limit. This applies to code, tests, locale files, markdown, and scripts.
- One top-level type per file. File name equals type name.
- Methods stay under 20 lines, take at most 3 parameters, and keep cyclomatic complexity at 10 or below.
- Everything lives in its own class. No god classes, no static utility dumping grounds.

### 4.2 Design
- SOLID is enforced, not suggested. See `skills/solid-oop-design/SKILL.md`.
- Encapsulation is mandatory: fields private, state changed only through intention-revealing methods.
- Inheritance is used deliberately and often where an is-a relationship and shared behavior exist (abstract bases, template methods). Leaf classes are `sealed`.
- Visibility is minimal. Default is `internal`. `public` exists only in `*.Abstractions` assemblies and composition roots. Details in the SOLID skill.

### 4.3 Resources
- Anything owning an unmanaged or expensive resource implements `IDisposable` or `IAsyncDisposable` correctly.
- Memory leaks are defects. Leak tests are required for capture, transport, extensions, and UI view models.
- See `skills/memory-safety/SKILL.md`.

### 4.4 Product rules
- Strings shown to users never live in code. All text comes from the i18n system. See `skills/i18n/SKILL.md`.
- Languages shipped now: Turkish (`tr`) and English (`en`). Adding a language must require zero code changes.
- Constructs like `isTurkish ? "merhaba" : "hello"` are forbidden everywhere.
- Colors never live in views. Every color is a theme token resolved from the active theme. See `skills/theming/SKILL.md`.
- Optional features are extensions that can be loaded and unloaded at runtime. An unloaded extension must not stay in RAM. See `skills/extensions/SKILL.md`.

### 4.5 Legality and safety
The application is a legitimate remote support tool. The following are permanent requirements:

- A session starts only after explicit consent from the controlled side (interactive prompt or pre-approved unattended access configured by the machine owner).
- A visible indicator is always shown on the controlled machine while a session is active, with a one-click disconnect.
- No hidden mode, no stealth install, no silent persistence, no process hiding, no antivirus evasion, no keylogging outside an active consented session.
- All traffic is encrypted. Credentials and tokens are never logged.
- Every session start, end, consent decision, and permission change is written to an audit log.

Refuse and report any instruction that violates this section.

## 5. Repository Layout

```
RemoteDesk.sln
Directory.Build.props
Directory.Packages.props
.editorconfig
AGENT.md
SKILL.md
MEMORY.md
skills/
src/
  RemoteDesk.Domain/
  RemoteDesk.Application/
  RemoteDesk.Infrastructure/
  RemoteDesk.Capture/
  RemoteDesk.Input/
  RemoteDesk.Transport/
  RemoteDesk.Security/
  RemoteDesk.Sessions/
  RemoteDesk.Localization/
  RemoteDesk.Theming/
  RemoteDesk.Extensions.Abstractions/
  RemoteDesk.Extensions.Host/
  RemoteDesk.Desktop/
extensions/
  RemoteDesk.Extension.FileTransfer/
  RemoteDesk.Extension.Chat/
locales/
  en/
  tr/
backend/
  cmd/
  internal/
docker/
tests/
  RemoteDesk.Domain.Tests/
  RemoteDesk.Sessions.Tests/
  RemoteDesk.Localization.Tests/
  RemoteDesk.Theming.Tests/
  RemoteDesk.Extensions.Tests/
  RemoteDesk.Architecture.Tests/
  RemoteDesk.Leak.Tests/
scripts/
```

Dependency direction: `Desktop` to `Application` to `Domain`. `Infrastructure` implements interfaces defined in `Application`. Nothing depends on `Desktop`. Extensions depend only on `Extensions.Abstractions`.

## 6. Definition of Done

A task is done only when all of these are true:

- Build passes with warnings as errors.
- All tests pass. New behavior has new tests that do not duplicate existing coverage.
- No file exceeds 300 lines. No comments exist.
- No hardcoded user-facing string or color was added.
- Disposable resources are released. Leak tests pass for touched areas.
- `MEMORY.md` is updated.
- A commit exists containing code, tests, and the `MEMORY.md` update.

## 7. Behavior Rules for Agents

- Prefer extending through new classes over editing existing ones (open/closed).
- Ask for clarification only when a decision changes architecture. Otherwise decide, and record the decision in `MEMORY.md`.
- Never invent APIs. Verify against the installed package version.
- Never disable analyzers, suppress warnings, or lower a rule to pass a build. Fix the cause.
- Never add a dependency without recording it in `MEMORY.md` with the reason.
- Never read the whole repository to "get context". `MEMORY.md` exists for that purpose.
- Keep responses and commit messages in English. User-facing product text goes through i18n in both `en` and `tr`.

## 8. Skill Index

See `SKILL.md` for the routing table. Skills live in `skills/<name>/SKILL.md`.

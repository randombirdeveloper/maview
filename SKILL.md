---
name: remotedesk-engineering
description: Master skill for the RemoteDesk C# .NET remote desktop project. Use for any task that creates, edits, reviews, tests, or commits code in this repository, including C# clean code, SOLID design, memory safety, testing, i18n, theming, extensions, remote sessions, Go backend, Docker, and git workflow.
---

# RemoteDesk Engineering Skill

Entry point for all engineering work in this repository. This file routes to focused skills so only the relevant knowledge is loaded.

## Always do first

1. Read `AGENT.md` once per session.
2. Read `MEMORY.md` at the start of every task. It is mandatory.
3. Pick the matching skill below. Load only what the task needs.

## Routing Table

| If the task involves | Load |
|---|---|
| Writing or refactoring any C# code, naming, file size, formatting | `skills/csharp-clean-code/SKILL.md` |
| Class design, interfaces, inheritance, encapsulation, visibility | `skills/solid-oop-design/SKILL.md` |
| Dispose, streams, buffers, bitmaps, events, leaks, profiling | `skills/memory-safety/SKILL.md` |
| Any test, test naming, coverage planning, leak tests | `skills/testing/SKILL.md` |
| User-visible text, languages, locale files, formatting of dates and numbers | `skills/i18n/SKILL.md` |
| Colors, theme modes, palettes, primary color, styling | `skills/theming/SKILL.md` |
| Plugins, optional features, load and unload, manifests | `skills/extensions/SKILL.md` |
| Connections, consent, capture, input, session history, thumbnails | `skills/remote-sessions/SKILL.md` |
| Go services, signaling, relay, Dockerfiles, Compose | `skills/go-backend-docker/SKILL.md` |
| Commits, hooks, branching, MEMORY.md updates | `skills/git-workflow/SKILL.md` |

Most tasks need two or three skills. A new feature typically needs `solid-oop-design`, `testing`, `git-workflow`, plus its domain skill.

## Standard Workflow

```
Read MEMORY.md
  -> choose skills
  -> design classes (one responsibility each)
  -> write tests that cover new behavior only
  -> implement
  -> dotnet build -warnaserror
  -> dotnet test
  -> run scripts/check-rules.sh
  -> update MEMORY.md
  -> git commit
```

## Quick Reference of Global Limits

| Limit | Value |
|---|---|
| Max lines per file | 300 |
| Max lines per method | 20 |
| Max parameters per method | 3 |
| Max cyclomatic complexity | 10 |
| Comments allowed | 0 |
| Default visibility | internal |
| Class default modifier | sealed |
| Commits per change | at least 1, mandatory |

## Anti-patterns that must never appear

- `language == "tr" ? ... : ...` or any language branching in code.
- `Color.FromRgb(...)` or hex literals inside views or view models.
- `static` mutable state, service locators, `Thread.Sleep` in production code.
- `catch (Exception)` that swallows errors.
- Event subscriptions without matching unsubscription.
- `new HttpClient()` per request.
- Disposable objects created without an owner responsible for disposal.
- Extensions referencing host internals.
- A thumbnail or record looked up by list index instead of by `SessionId`.

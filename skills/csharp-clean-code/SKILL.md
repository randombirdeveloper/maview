---
name: csharp-clean-code
description: C# 14 and .NET 10 clean code standards for RemoteDesk. Use when writing, refactoring, or reviewing any C# code, including naming, file size limits, no-comment policy, nullable handling, async, error handling, and analyzer configuration.
---

# C# Clean Code (2026 Standards)

## 1. No comments

Zero comments of any kind: line, block, XML documentation, region markers, TODO, commented-out code.
Express intent through names, small types, and small methods. Pending work is recorded in `MEMORY.md`.

Bad:
```csharp
if (s.State == 3)
```

Good:
```csharp
if (session.IsActive)
```

Replace magic values with enums, constants in dedicated classes, or value objects.

## 2. File and method limits

| Item | Limit |
|---|---|
| Lines per file | 300 |
| Lines per method | 20 |
| Parameters per method | 3 (use a parameter object or record beyond that) |
| Nesting depth | 2 |
| Cyclomatic complexity | 10 |
| Constructor dependencies | 5 |

When a file nears 250 lines, split it. When a constructor exceeds 5 dependencies, the class has too many responsibilities.

## 3. One type per file

File `SessionThumbnailWriter.cs` contains only `SessionThumbnailWriter`. Small related records and enums still get their own file.

## 4. Language features to use

- File-scoped namespaces.
- Primary constructors for dependency injection.
- `record` and `record struct` for immutable data and value objects.
- `required` and `init` for mandatory immutable properties.
- Collection expressions: `[]`, `[.. items]`.
- Pattern matching and switch expressions instead of long `if` chains.
- The `field` keyword for properties that need validation without a manual backing field.
- Extension members where they improve readability, kept in focused static classes per type.
- `readonly struct` for small value types on hot paths.
- `nameof` over string literals for identifiers.

Example:
```csharp
namespace RemoteDesk.Sessions;

internal sealed class SessionTitleFormatter(ILocalizer localizer)
{
    public string Format(SessionRecord record) => record.Direction switch
    {
        SessionDirection.Incoming => localizer[SessionKeys.IncomingTitle, record.PeerName],
        SessionDirection.Outgoing => localizer[SessionKeys.OutgoingTitle, record.PeerName],
        _ => throw new UnreachableException()
    };
}
```

## 5. Nullability

`<Nullable>enable</Nullable>` everywhere with warnings as errors.
- Never use the null-forgiving operator `!` in production code.
- Return empty collections, never null.
- Use `ArgumentNullException.ThrowIfNull` at public boundaries only. Internal code relies on the type system.
- Model absence with result types or `TryXxx` methods, not with magic values.

## 6. Async

- Async all the way. No `.Result`, no `.Wait()`, no `async void` except UI event handlers wrapped by a command.
- Every async method that can be cancelled accepts a `CancellationToken` as the last parameter.
- Library code uses `ConfigureAwait(false)`. UI layer does not.
- Return `ValueTask` only on proven hot paths.
- Fire-and-forget is forbidden. Use a hosted background service with a queue.

## 7. Error handling

- Exceptions for exceptional states only. Expected failures return a result type.
- Catch the narrowest exception type. Never swallow. Log with context, then rethrow or translate.
- Custom exceptions live in their own files and derive from a project base exception.
- Validate at boundaries, trust inside.

## 8. Naming

| Kind | Rule | Example |
|---|---|---|
| Interface | `I` prefix, role noun | `ISessionCatalog` |
| Abstract base | `Base` suffix | `SessionHandlerBase` |
| Implementation | Specific noun | `SqliteSessionCatalog` |
| Factory | `Factory` suffix | `ThemeFactory` |
| Async method | `Async` suffix | `LoadAsync` |
| Boolean | `Is`, `Has`, `Can` prefix | `IsConnected` |
| Private field | `_camelCase` | `_frames` |

Avoid `Manager`, `Helper`, `Util`, `Common`, `Data` as type names. They hide missing abstractions.

## 9. Project configuration

`Directory.Build.props`:
```xml
<Project>
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <LangVersion>14</LangVersion>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <AnalysisMode>All</AnalysisMode>
    <EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
    <Deterministic>true</Deterministic>
    <InvariantGlobalization>false</InvariantGlobalization>
  </PropertyGroup>
</Project>
```

Use `Directory.Packages.props` with central package management. Pin versions. Record every new package in `MEMORY.md`.

`.editorconfig` must enforce: file-scoped namespaces, `var` when type is apparent, `sealed` classes, no unused usings, braces required, and severity `error` for CA2000, CA2213, CA1001, CA1816, CA1063, CA1062 at boundaries, and IDE0005.

## 10. Dependency injection

- Constructor injection only. No service locator, no static access.
- Register by interface in one `ServiceCollectionExtensions` class per module.
- Lifetimes are explicit and justified: singleton for stateless or app-wide, scoped for session, transient for cheap objects.
- Disposable transient services are forbidden unless created through a factory that owns disposal.

## 11. Logging

- `ILogger<T>` with source-generated `[LoggerMessage]` methods in a dedicated `*Log` partial class per component.
- Structured fields, never string interpolation.
- Never log secrets, session codes, tokens, or captured pixels.

## 12. Review checklist

- [ ] No comments, no regions.
- [ ] File under 300 lines, methods under 20.
- [ ] One responsibility per class.
- [ ] No hardcoded text or colors.
- [ ] Nullable clean, no `!`.
- [ ] Cancellation tokens flow through.
- [ ] Disposables owned and released.

---
name: testing
description: Testing strategy for RemoteDesk with xUnit, architecture tests, leak tests, i18n parity tests, and theme tests. Use when writing or reviewing any test, deciding what to test, or avoiding duplicated test coverage.
---

# Testing Strategy

Everything is tested. Tests do not repeat each other. Every test has exactly one reason to fail and covers behavior no other test covers.

## 1. Tools

| Purpose | Tool |
|---|---|
| Framework | xUnit v3 |
| Assertions | Shouldly |
| Mocking | NSubstitute |
| Architecture rules | NetArchTest.Rules |
| Integration with containers | Testcontainers |
| UI view model tests | Avalonia.Headless.XUnit |
| Mutation testing | Stryker.NET (periodic) |
| Go backend | `testing`, `testify`, `goleak` |

## 2. Test pyramid and projects

| Layer | Project | Scope |
|---|---|---|
| Unit | `*.Tests` per module | One class, collaborators faked |
| Contract | `RemoteDesk.Extensions.Tests` | Every extension satisfies the extension contract |
| Integration | `RemoteDesk.Integration.Tests` | SQLite, file storage, loopback transport |
| Architecture | `RemoteDesk.Architecture.Tests` | Layering, visibility, naming, size limits |
| Leak | `RemoteDesk.Leak.Tests` | Memory and handle release |
| Localization | `RemoteDesk.Localization.Tests` | Locale catalogs |
| Theming | `RemoteDesk.Theming.Tests` | Theme composition and tokens |

## 3. No duplicated coverage

Rules to keep tests distinct:

1. One behavior, one test location. Before writing a test, search the module's `COVERAGE.md` index (generated list of test names per module) for the behavior.
2. Unit tests verify a class in isolation. Integration tests verify wiring between real components and do not re-assert unit rules.
3. Architecture tests check structure. They do not check behavior.
4. Parameterized tests (`[Theory]`) replace copy-pasted tests that differ only in data.
5. A bug fix adds one regression test that fails before the fix and covers only that bug.
6. Test base classes share setup, never assertions.
7. If two tests would fail for the same code change, delete one.

## 4. Naming and shape

Pattern: `Method_Scenario_ExpectedResult`.

```csharp
namespace RemoteDesk.Sessions.Tests.Catalog;

public sealed class SessionCatalogTests
{
    private readonly ISessionRepository _repository = Substitute.For<ISessionRepository>();
    private readonly SessionCatalog _catalog;

    public SessionCatalogTests()
    {
        _catalog = new SessionCatalog(_repository);
    }

    [Fact]
    public async Task ListAsync_WhenSessionsExist_ReturnsNewestFirst()
    {
        var older = SessionRecordFactory.EndedAt(Clock.Hours(1));
        var newer = SessionRecordFactory.EndedAt(Clock.Hours(2));
        _repository.GetAllAsync(Arg.Any<CancellationToken>()).Returns([older, newer]);

        var result = await _catalog.ListAsync(CancellationToken.None);

        result.Select(s => s.Id).ShouldBe([newer.Id, older.Id]);
    }
}
```

- Arrange, Act, Assert separated by blank lines. No comments labeling them.
- One logical assertion per test.
- Test data comes from builders and factories in a `*.Testing` helper project, one class per entity.
- Time, randomness, and file system are injected (`TimeProvider`, `IFileSystem`) so tests are deterministic.
- No `Thread.Sleep`. Use fake time or awaitable signals.
- Test files obey the same 300 line limit and no-comment rule.

## 5. What each area must test

### Domain
State transitions, invariants, value object equality, invalid construction.

### Sessions
- Catalog ordering and filtering.
- Thumbnail path resolves from `SessionId` and never from list position.
- Two sessions started at the same instant keep separate thumbnails.
- Deleting a session deletes its thumbnail and nothing else.
- Retention sweeper removes only expired sessions.

### Security
Consent required before start, consent denial ends the attempt, revocation stops capture, audit entries written for each event, no secrets in log output.

### Localization
- Key parity: every key in `en` exists in `tr` and the reverse.
- No unused keys, no keys referenced in code but missing in files.
- Placeholder parity: same placeholders in every language for a key.
- Plural rules for `tr` and `en`.
- Fallback chain when a key is missing.
- Culture formatting of dates and numbers.
- Source scan: no ternary or `if` on language codes in production code.

### Theming
- Every background scheme defines every token.
- Every primary palette defines every shade.
- Composition of each scheme with each palette yields contrast ratio at or above 4.5 for text on surface and on primary.
- Default is Dark Gray with Red.
- Switching theme raises exactly one change notification.

### Extensions
- Contract test run against every extension: manifest valid, load, unload, reload.
- Permission denial blocks the guarded capability.
- Failing extension does not break the host.
- Unload leaves no live reference (see leak tests).

### Architecture (NetArchTest)
- Domain depends on nothing.
- Application depends only on Domain.
- No project references `Desktop` except the composition root.
- Extensions reference only `Extensions.Abstractions`.
- Concrete classes are sealed unless abstract bases.
- Implementations are `internal`.
- No type named Manager, Helper, Util.
- Source scan: no file over 300 lines, no comment tokens, no hex color literals outside theme files.

### Leak tests
```csharp
namespace RemoteDesk.Leak.Tests;

public sealed class ExtensionUnloadLeakTests
{
    [Fact]
    public async Task Unload_AfterLoad_AllowsAssemblyContextToBeCollected()
    {
        var weakReference = await ExtensionLeakProbe.LoadAndUnloadAsync(ExtensionFixtures.Chat);

        ExtensionLeakProbe.ForceCollection(weakReference);

        weakReference.IsAlive.ShouldBeFalse();
    }
}
```
Leak probes load in a separate non-inlined method so no stack reference keeps the object alive.

Also test: session close releases frame leases, view model dispose removes subscriptions, thumbnail cache eviction disposes images, and a looped session run keeps heap growth under the budget.

## 6. Test data and fixtures

- Fixtures live in `tests/Shared/RemoteDesk.Testing/`.
- One builder per aggregate. No giant shared fixture class.
- Integration tests use temporary directories and in-memory SQLite, cleaned in `DisposeAsync`.

## 7. CI gates

- All tests green.
- Line coverage at or above 85 percent on Domain, Application, Sessions, Localization, Theming, Security.
- Branch coverage at or above 75 percent.
- Mutation score tracked monthly, target 70 percent on Domain.
- Flaky test policy: quarantine within 24 hours, fix within one week, record in `MEMORY.md`.

## 8. Review checklist

- [ ] New behavior has a new test. Existing behavior was not re-tested.
- [ ] Test name states scenario and expectation.
- [ ] One reason to fail.
- [ ] Deterministic, no sleeps, no real clock.
- [ ] No comments, under 300 lines.
- [ ] Leak test added for disposable-owning code.

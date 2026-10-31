---
name: solid-oop-design
description: SOLID, encapsulation, inheritance, and visibility rules for RemoteDesk. Use when designing classes, interfaces, abstract bases, access modifiers, assembly boundaries, or splitting large classes into modules.
---

# SOLID and Object-Oriented Design

## 1. Principles applied to this project

| Principle | Rule in this repository |
|---|---|
| Single Responsibility | One reason to change per class. A class that needs "and" in its description is split. |
| Open/Closed | New behavior arrives as new classes (strategies, extensions), not edits to existing ones. |
| Liskov Substitution | Every subclass is usable wherever its base is expected. Derived classes never throw `NotSupportedException` for inherited members. |
| Interface Segregation | Small role interfaces. `IFrameSource`, `IFrameSink`, not `IFrameEngine`. |
| Dependency Inversion | High-level code depends on abstractions defined in `Application` or `*.Abstractions`. Infrastructure implements them. |

## 2. Encapsulation

- All fields are private. State is mutated only by methods named for the business action: `session.End(endedAt)`, not `session.Status = Ended`.
- Setters are `init` or `private set`. Public mutable collections are forbidden. Expose `IReadOnlyList<T>`.
- Invariants are enforced inside the type that owns them. Constructors and factory methods never return an invalid object.
- Prefer value objects (`SessionId`, `PeerName`, `ThumbnailPath`) over primitives.

Example:
```csharp
namespace RemoteDesk.Domain;

public sealed class SessionRecord
{
    private readonly List<SessionEvent> _events = [];

    private SessionRecord(SessionId id, PeerIdentity peer, DateTimeOffset startedAt)
    {
        Id = id;
        Peer = peer;
        StartedAt = startedAt;
    }

    public SessionId Id { get; }
    public PeerIdentity Peer { get; }
    public DateTimeOffset StartedAt { get; }
    public DateTimeOffset? EndedAt { get; private set; }
    public IReadOnlyList<SessionEvent> Events => _events;
    public bool IsActive => EndedAt is null;

    public static SessionRecord Start(PeerIdentity peer, DateTimeOffset now) =>
        new(SessionId.CreateNew(), peer, now);

    public void End(DateTimeOffset endedAt)
    {
        if (!IsActive)
        {
            throw new SessionAlreadyEndedException(Id);
        }

        EndedAt = endedAt;
        _events.Add(SessionEvent.Ended(endedAt));
    }
}
```

## 3. Inheritance (used deliberately and often)

Use inheritance when there is a true is-a relationship and shared behavior. Typical places:

- Template method bases: `SessionHandlerBase` defines the flow (validate, consent, execute, audit); leaves override single steps.
- `ExtensionBase` handles lifecycle, disposal, and localization registration; concrete extensions override `OnLoadAsync` and `OnUnloadAsync`.
- `BackgroundSchemeBase` provides token resolution; `LightScheme`, `DarkScheme`, `GrayScheme`, `DarkGrayScheme` derive from it.
- `RepositoryBase<TEntity, TId>` for shared SQLite plumbing.
- `ViewModelBase` with change notification and disposal of subscriptions.
- `DisposableBase` implementing the dispose pattern once.

Rules:
- Base classes are `abstract` with `protected` extension points. Keep the base surface small.
- Mark overridden members `sealed override` when further overriding would break the contract.
- Leaf classes are `sealed`.
- Hierarchies stay at most 3 levels deep.
- If a subclass only reuses code without an is-a relationship, use composition instead.
- Never expose a protected mutable field. Protected members are methods or read-only properties.

Template method example:
```csharp
namespace RemoteDesk.Application;

public abstract class SessionHandlerBase<TRequest, TResult>
{
    public async Task<TResult> HandleAsync(TRequest request, CancellationToken cancellationToken)
    {
        Validate(request);
        await AuthorizeAsync(request, cancellationToken).ConfigureAwait(false);
        var result = await ExecuteAsync(request, cancellationToken).ConfigureAwait(false);
        await AuditAsync(request, result, cancellationToken).ConfigureAwait(false);
        return result;
    }

    protected abstract void Validate(TRequest request);
    protected abstract Task AuthorizeAsync(TRequest request, CancellationToken cancellationToken);
    protected abstract Task<TResult> ExecuteAsync(TRequest request, CancellationToken cancellationToken);
    protected abstract Task AuditAsync(TRequest request, TResult result, CancellationToken cancellationToken);
}
```

## 4. Visibility rules

| Modifier | Where allowed |
|---|---|
| `private` | Default for members. |
| `private protected` | Extension points only for types in the same assembly. |
| `protected` | Template method hooks in abstract bases. |
| `internal` | Default for types. Implementations, handlers, view models, helpers. |
| `public` | Only contracts in `*.Abstractions`, domain entities and value objects, and composition-root entry points. |

- Every concrete class is `sealed` unless it is designed as a base.
- Implementations of interfaces are `internal sealed`, registered by a public `AddXxx` extension method.
- `InternalsVisibleTo` is allowed only for the matching test assembly.
- Architecture tests (NetArchTest) enforce these rules. See `skills/testing/SKILL.md`.

## 5. Splitting guidance

When a class grows, split by these axes in order:

1. Separate reading from writing.
2. Separate orchestration from rules.
3. Separate mapping and formatting into their own classes.
4. Separate infrastructure concerns (IO, time, randomness) behind interfaces.
5. Extract a strategy per variant instead of a `switch` inside the class.

Typical module split for a feature:

```
Sessions/
  Catalog/SessionCatalog.cs
  Catalog/SessionCatalogQuery.cs
  Thumbnails/ThumbnailStore.cs
  Thumbnails/ThumbnailEncoder.cs
  Thumbnails/ThumbnailPathResolver.cs
  Retention/RetentionPolicy.cs
  Retention/RetentionSweeper.cs
```

## 6. Patterns that fit this project

| Need | Pattern |
|---|---|
| Interchangeable behavior (codecs, capture backends) | Strategy |
| Theme and locale creation | Factory |
| Session workflow | Template Method |
| Extension contributions | Registry with contribution points |
| Cross-cutting (audit, logging) | Decorator |
| UI events | Mediator or event aggregator with weak subscriptions |
| Immutable configuration | Options pattern with validation |

## 7. Review checklist

- [ ] Each class has one responsibility.
- [ ] New behavior added without editing stable classes.
- [ ] No subclass weakens a base contract.
- [ ] Interfaces are small and role-based.
- [ ] No public mutable state.
- [ ] Types are `internal sealed` unless a contract.

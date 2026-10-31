---
name: memory-safety
description: Memory management, IDisposable, leak prevention, and performance rules for RemoteDesk. Use when handling streams, screen frames, bitmaps, buffers, events, timers, native handles, extensions, or when investigating RAM growth and leaks.
---

# Memory Safety and Resource Management

Remote desktop software runs for hours and moves large frames continuously. A small leak per frame becomes gigabytes. Every resource has an owner and a release path.

## 1. Ownership rule

For every disposable object, one class is the owner. The owner disposes it. If ownership transfers, the transfer is explicit in the type (a factory returns it, a method named `Take` or `Detach` hands it over).

- Creator owns by default.
- Injected dependencies are never disposed by the receiver.
- Collections of disposables are owned by the class that holds them and disposed in its `Dispose`.

## 2. Dispose pattern

Implement once in `DisposableBase` and `AsyncDisposableBase`. Do not hand-write the pattern repeatedly.

```csharp
namespace RemoteDesk.Infrastructure;

public abstract class DisposableBase : IDisposable
{
    private int _disposed;

    protected bool IsDisposed => Volatile.Read(ref _disposed) == 1;

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1)
        {
            return;
        }

        DisposeManaged();
        GC.SuppressFinalize(this);
    }

    protected abstract void DisposeManaged();

    protected void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(IsDisposed, this);
}
```

Rules:
- Dispose is idempotent and never throws.
- Implement `IAsyncDisposable` for anything that flushes IO or awaits shutdown. Prefer `await using`.
- Finalizers only for types that directly hold native handles, and prefer `SafeHandle` instead.
- `using` declarations (`using var x = ...;`) for local scope.
- Public methods call `ThrowIfDisposed()` first.

## 3. Hot path buffers

Screen frames dominate memory. Never allocate a new `byte[]` per frame.

| Need | Use |
|---|---|
| Temporary arrays | `ArrayPool<byte>.Shared.Rent` and `Return` in `finally` |
| Long-lived pooled frames | `FramePool` owning `IMemoryOwner<byte>` |
| Slicing data | `Span<T>`, `ReadOnlySpan<T>`, `Memory<T>` |
| Large streams | `RecyclableMemoryStream` or `System.IO.Pipelines` |
| Small fixed buffers | `stackalloc` under 512 bytes |
| Short-lived value types | `readonly struct`, avoid boxing |

Frame lifecycle:
```
Capture rents frame -> Encoder reads -> Transport sends -> last consumer returns frame to pool
```
A `FrameLease` type with reference counting makes the last consumer return the buffer. The lease is disposable. Forgetting to dispose it is caught by leak tests.

Always clear sensitive buffers on return when they carried credentials (`clearArray: true`).

## 4. Events, timers, and subscriptions

Most managed leaks come from events and closures.

- Every `+=` has a matching `-=` in `Dispose`.
- Prefer weak subscriptions (`WeakEventManager` or an event aggregator with weak references) for long-lived publishers.
- Timers (`PeriodicTimer`, `DispatcherTimer`) are disposed. Prefer `PeriodicTimer` inside a cancellable loop.
- `CancellationTokenSource` is disposed. Linked sources are disposed too.
- Lambdas that capture `this` and are stored in long-lived objects are forbidden.
- Static events and static collections are forbidden.
- Avalonia bindings and subscriptions are released in `OnDetachedFromVisualTree` or view model `Dispose`.

Subscription holder:
```csharp
namespace RemoteDesk.Desktop.Infrastructure;

internal sealed class SubscriptionBag : IDisposable
{
    private readonly List<IDisposable> _subscriptions = [];

    public void Add(IDisposable subscription) => _subscriptions.Add(subscription);

    public void Dispose()
    {
        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }

        _subscriptions.Clear();
    }
}
```

## 5. Images and thumbnails

- Bitmaps, `SKBitmap`, `Stream`, and decoders are disposed immediately after use.
- Session list thumbnails load lazily when the row becomes visible and are released when it scrolls out (virtualized list, bounded LRU cache with a byte budget).
- Cache entries hold decoded images with a hard size limit. Eviction disposes the image.
- Never keep a full-resolution frame to produce a thumbnail later. Downscale at capture time into a small buffer.

## 6. HTTP, sockets, and tasks

- `IHttpClientFactory` or a single long-lived `HttpClient`. Never `new HttpClient()` per call.
- Sockets, streams, and QUIC connections are owned by one session object and closed with it.
- Background loops accept a `CancellationToken` and end when the owner is disposed.
- Await or track every started task. No orphan tasks.
- Bounded `Channel<T>` for producer-consumer. Unbounded queues are forbidden because they grow without limit under slow consumers.

## 7. Extensions

Unloading an extension must free its memory. See `skills/extensions/SKILL.md`. In short: collectible `AssemblyLoadContext`, no host references to extension types after unload, verified with `WeakReference` leak tests.

## 8. GC and runtime settings

- Use workstation concurrent GC for the desktop app.
- Enable `TieredPGO` and ReadyToRun for startup.
- Avoid forcing `GC.Collect()` in production code. Only leak tests call it.
- Keep large object heap allocations rare (arrays over 85,000 bytes). Pool them.

## 9. Analyzers that must be errors

CA1001, CA1063, CA1816, CA2000, CA2213, CA2215, CA2016, CA1849, CA2007 (library projects), IDISP001 to IDISP017 (IDisposableAnalyzers package).

## 10. Verification toolbox

| Tool | Use |
|---|---|
| `dotnet-counters` | Live GC heap, allocation rate, gen 2 count |
| `dotnet-gcdump` | Heap snapshot, find retained roots |
| `dotnet-trace` | Allocation and CPU traces |
| JetBrains dotMemory | Snapshot comparison between session open and close |
| Leak tests | Automated `WeakReference` checks in CI |
| 30 minute soak test | Simulated session with frame loop, memory must plateau |

Pass criteria for the soak test: after warmup, gen 2 heap size grows by less than 2 percent over 30 minutes, handle count and thread count stay flat, and after the session closes the heap returns near baseline.

## 11. Review checklist

- [ ] Every disposable has one owner and a dispose path.
- [ ] No per-frame array allocation.
- [ ] Every event subscription is released.
- [ ] Every `CancellationTokenSource` and timer is disposed.
- [ ] No static mutable state.
- [ ] Caches are bounded and dispose evicted values.
- [ ] Leak test exists for the touched component.
- [ ] `MEMORY.md` Known Issues updated if a leak was found.

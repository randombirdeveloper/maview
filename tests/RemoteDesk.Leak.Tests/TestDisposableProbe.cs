using RemoteDesk.Infrastructure;

namespace RemoteDesk.Leak.Tests;

internal sealed class TestDisposableProbe(Action onDisposed) : DisposableBase
{
    public void ExecuteGuardedAction() => ThrowIfDisposed();

    public void TriggerRedundantCleanup() => Dispose(true);

    protected override void DisposeManaged() => onDisposed();
}

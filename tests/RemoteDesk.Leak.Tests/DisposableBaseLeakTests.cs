using Shouldly;
using Xunit;

namespace RemoteDesk.Leak.Tests;

public sealed class DisposableBaseLeakTests
{
    [Fact]
    public void Dispose_WhenCalledAfterRedundantCleanup_ExecutesDisposeManagedOnce()
    {
        var disposeCount = 0;

        using (var probe = new TestDisposableProbe(() => disposeCount++))
        {
            probe.TriggerRedundantCleanup();
        }

        disposeCount.ShouldBe(1);
    }

    [Fact]
    public void ExecuteGuardedAction_WhenAlreadyCleanedUp_ThrowsObjectDisposedException()
    {
        using var probe = new TestDisposableProbe(static () => { });
        probe.TriggerRedundantCleanup();

        Should.Throw<ObjectDisposedException>(probe.ExecuteGuardedAction);
    }
}

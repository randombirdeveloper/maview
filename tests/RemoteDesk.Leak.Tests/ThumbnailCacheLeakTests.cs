using RemoteDesk.Domain;
using RemoteDesk.Sessions.Thumbnails;
using Shouldly;
using Xunit;

namespace RemoteDesk.Leak.Tests;

public sealed class ThumbnailCacheLeakTests
{
    [Fact]
    public void CacheThumbnail_WhenByteBudgetExceeded_EvictsAndDisposesOldestItem()
    {
        using var cache = new BoundedThumbnailCache(maxBytes: 100);
        var firstDisposed = false;
        var secondDisposed = false;
        var firstId = SessionId.CreateNew();
        var secondId = SessionId.CreateNew();

        cache.CacheThumbnail(firstId, 60, () => firstDisposed = true);
        cache.CacheThumbnail(secondId, 60, () => secondDisposed = true);

        firstDisposed.ShouldBeTrue();
        secondDisposed.ShouldBeFalse();
        cache.CurrentBytes.ShouldBe(60);
        cache.TryTouch(firstId).ShouldBeFalse();
        cache.TryTouch(secondId).ShouldBeTrue();
    }
}

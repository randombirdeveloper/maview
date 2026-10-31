using Shouldly;
using Xunit;

namespace RemoteDesk.Domain.Tests;

public sealed class SessionRecordTests
{
    private static readonly PeerIdentity SamplePeer = new(new PeerId("peer-01"), new PeerName("Workstation"));
    private static readonly DateTimeOffset BaseTime = new(2026, 10, 31, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Start_WhenCreated_IsActiveWithStartedEvent()
    {
        var session = SessionRecord.Start(SamplePeer, SessionDirection.Incoming, BaseTime);

        session.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void End_WhenActive_MarksSessionEnded()
    {
        var session = SessionRecord.Start(SamplePeer, SessionDirection.Outgoing, BaseTime);
        var endedAt = BaseTime.AddMinutes(15);

        session.End(endedAt);

        session.EndedAt.ShouldBe(endedAt);
    }

    [Fact]
    public void End_WhenAlreadyEnded_ThrowsSessionAlreadyEndedException()
    {
        var session = SessionRecord.Start(SamplePeer, SessionDirection.Incoming, BaseTime);
        session.End(BaseTime.AddMinutes(5));

        Should.Throw<SessionAlreadyEndedException>(() => session.End(BaseTime.AddMinutes(10)));
    }

    [Fact]
    public void AttachThumbnail_WhenSessionIdMatches_AssignsThumbnailReference()
    {
        var session = SessionRecord.Start(SamplePeer, SessionDirection.Incoming, BaseTime);
        var thumbnail = new ThumbnailRef(
            session.Id,
            new ThumbnailPath("/tmp/thumb.webp"),
            new ThumbnailHash("abc123"));

        session.AttachThumbnail(thumbnail);

        session.Thumbnail.ShouldBe(thumbnail);
    }

    [Fact]
    public void AttachThumbnail_WhenSessionIdDiffers_ThrowsSessionThumbnailMismatchException()
    {
        var session = SessionRecord.Start(SamplePeer, SessionDirection.Incoming, BaseTime);
        var wrongThumbnail = new ThumbnailRef(
            SessionId.CreateNew(),
            new ThumbnailPath("/tmp/other.webp"),
            new ThumbnailHash("def456"));

        Should.Throw<SessionThumbnailMismatchException>(() => session.AttachThumbnail(wrongThumbnail));
    }
}

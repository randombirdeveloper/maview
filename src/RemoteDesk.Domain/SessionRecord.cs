namespace RemoteDesk.Domain;

public sealed class SessionRecord
{
    private readonly List<SessionEvent> _events = [];

    private SessionRecord(SessionRecordSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        Id = snapshot.Id;
        Peer = snapshot.Peer;
        Direction = snapshot.Direction;
        StartedAt = snapshot.StartedAt;
        EndedAt = snapshot.EndedAt;
        Thumbnail = snapshot.Thumbnail;
    }

    public SessionId Id { get; }
    public PeerIdentity Peer { get; }
    public SessionDirection Direction { get; }
    public DateTimeOffset StartedAt { get; }
    public DateTimeOffset? EndedAt { get; private set; }
    public ThumbnailRef? Thumbnail { get; private set; }
    public IReadOnlyList<SessionEvent> Events => _events;
    public bool IsActive => EndedAt is null;

    public static SessionRecord Start(PeerIdentity peer, SessionDirection direction, DateTimeOffset startedAt)
    {
        ArgumentNullException.ThrowIfNull(peer);
        var snapshot = new SessionRecordSnapshot(
            SessionId.CreateNew(),
            peer,
            direction,
            startedAt,
            null,
            null);
        var record = new SessionRecord(snapshot);
        record._events.Add(SessionEvent.Started(startedAt));
        return record;
    }

    public static SessionRecord Restore(SessionRecordSnapshot snapshot) =>
        new(snapshot);

    public void End(DateTimeOffset endedAt)
    {
        if (!IsActive)
        {
            throw new SessionAlreadyEndedException(Id);
        }

        EndedAt = endedAt;
        _events.Add(SessionEvent.Ended(endedAt));
    }

    public void AttachThumbnail(ThumbnailRef thumbnail)
    {
        ArgumentNullException.ThrowIfNull(thumbnail);
        if (thumbnail.SessionId != Id)
        {
            throw new SessionThumbnailMismatchException(Id, thumbnail.SessionId);
        }

        Thumbnail = thumbnail;
    }
}

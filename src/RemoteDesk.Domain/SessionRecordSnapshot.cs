namespace RemoteDesk.Domain;

public sealed record SessionRecordSnapshot(
    SessionId Id,
    PeerIdentity Peer,
    SessionDirection Direction,
    DateTimeOffset StartedAt,
    DateTimeOffset? EndedAt,
    ThumbnailRef? Thumbnail);

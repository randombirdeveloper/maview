using RemoteDesk.Domain;

namespace RemoteDesk.Sessions.Thumbnails;

public sealed record ThumbnailReadResult(
    SessionId SessionId,
    ReadOnlyMemory<byte> Payload,
    bool IsPlaceholder);

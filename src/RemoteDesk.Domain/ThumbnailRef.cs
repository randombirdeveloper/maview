namespace RemoteDesk.Domain;

public sealed record ThumbnailRef(SessionId SessionId, ThumbnailPath Path, ThumbnailHash Sha256);

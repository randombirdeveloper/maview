using RemoteDesk.Domain;

namespace RemoteDesk.Sessions.Thumbnails;

internal sealed class ThumbnailPathResolver(string baseDirectory)
{
    public string ResolveSessionDirectory(SessionId sessionId) =>
        Path.Combine(baseDirectory, "sessions", sessionId.ToString());

    public ThumbnailPath ResolveImagePath(SessionId sessionId) =>
        new(Path.Combine(ResolveSessionDirectory(sessionId), "thumbnail.webp"));

    public string ResolveHashFilePath(SessionId sessionId) =>
        Path.Combine(ResolveSessionDirectory(sessionId), "thumbnail.sha256");

    public string ResolveTempFilePath(SessionId sessionId) =>
        Path.Combine(ResolveSessionDirectory(sessionId), "thumbnail.tmp");
}

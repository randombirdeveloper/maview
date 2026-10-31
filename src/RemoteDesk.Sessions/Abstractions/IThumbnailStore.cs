using RemoteDesk.Domain;
using RemoteDesk.Sessions.Thumbnails;

namespace RemoteDesk.Sessions.Abstractions;

public interface IThumbnailStore
{
    Task<ThumbnailRef> SaveAsync(
        SessionId sessionId,
        ReadOnlyMemory<byte> rawFrameBytes,
        CancellationToken cancellationToken);

    Task<ThumbnailReadResult> ReadVerifiedAsync(
        SessionId sessionId,
        CancellationToken cancellationToken);

    void Delete(SessionId sessionId);
}

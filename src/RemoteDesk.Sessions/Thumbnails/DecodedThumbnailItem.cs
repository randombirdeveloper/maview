using RemoteDesk.Domain;
using RemoteDesk.Infrastructure;

namespace RemoteDesk.Sessions.Thumbnails;

public sealed class DecodedThumbnailItem(
    SessionId sessionId,
    int byteLength,
    Action? onDisposed = null) : DisposableBase
{
    public SessionId SessionId => sessionId;

    public int ByteLength => byteLength;

    public bool DispatchedDispose => IsDisposed;

    protected override void DisposeManaged() => onDisposed?.Invoke();
}

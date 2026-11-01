using RemoteDesk.Domain;

namespace RemoteDesk.Capture;

public interface IFrameSource
{
    void AttachExcludedWindow(IntPtr windowHandle);

    Task<FrameLease> CaptureFrameAsync(SessionId sessionId, CancellationToken cancellationToken);

    Task<FrameLease> CaptureLiveFrameAsync(SessionId sessionId, CancellationToken cancellationToken);

    Task<FrameLease> CaptureLiveFrameAsync(SessionId sessionId, FrameGeometry geometry, CancellationToken cancellationToken);
}

using RemoteDesk.Domain;

namespace RemoteDesk.Capture;

public interface IFrameSource
{
    Task<FrameLease> CaptureFrameAsync(SessionId sessionId, CancellationToken cancellationToken);
}

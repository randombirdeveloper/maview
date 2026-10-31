using RemoteDesk.Domain;

namespace RemoteDesk.Capture;

public sealed class DesktopScreenFrameSource(
    FramePool framePool,
    SimulatedDesktopFrameSource fallbackSource) : IFrameSource
{
    public const int LiveWidth = SimulatedDesktopFrameSource.LiveWidth;
    public const int LiveHeight = SimulatedDesktopFrameSource.LiveHeight;
    private readonly HashSet<IntPtr> _excludedWindows = [];

    public void AttachExcludedWindow(IntPtr windowHandle)
    {
        if (windowHandle == IntPtr.Zero)
        {
            foreach (var hwnd in _excludedWindows)
            {
                _ = Win32ScreenCaptureNative.SetWindowCaptureExclusion(hwnd, exclude: false);
            }

            _excludedWindows.Clear();
            return;
        }

        _ = _excludedWindows.Add(windowHandle);
        _ = Win32ScreenCaptureNative.SetWindowCaptureExclusion(windowHandle, exclude: true);
    }

    public Task<FrameLease> CaptureFrameAsync(SessionId sessionId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var lease = framePool.Rent(
            SimulatedDesktopFrameSource.DefaultWidth *
            SimulatedDesktopFrameSource.DefaultHeight *
            SimulatedDesktopFrameSource.BytesPerPixel);
        PopulateFrame(lease.Memory.Span, sessionId);
        return Task.FromResult(lease);
    }

    public Task<FrameLease> CaptureLiveFrameAsync(SessionId sessionId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var lease = framePool.Rent(
            LiveWidth *
            LiveHeight *
            SimulatedDesktopFrameSource.BytesPerPixel);
        PopulateLiveFrame(lease.Memory.Span, sessionId);
        return Task.FromResult(lease);
    }

    private void PopulateFrame(Span<byte> buffer, SessionId sessionId)
    {
        if (OperatingSystem.IsWindows() &&
            Win32ScreenCaptureNative.TryCaptureBgra32(
                buffer,
                SimulatedDesktopFrameSource.DefaultWidth,
                SimulatedDesktopFrameSource.DefaultHeight))
        {
            return;
        }

        fallbackSource.RenderScene(buffer, sessionId);
    }

    private void PopulateLiveFrame(Span<byte> buffer, SessionId sessionId)
    {
        if (OperatingSystem.IsWindows() &&
            Win32ScreenCaptureNative.TryCaptureBgra32(buffer, LiveWidth, LiveHeight))
        {
            return;
        }

        fallbackSource.RenderLiveScene(buffer, sessionId);
    }
}

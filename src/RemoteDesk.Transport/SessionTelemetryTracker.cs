namespace RemoteDesk.Transport;

public sealed class SessionTelemetryTracker(TimeProvider timeProvider)
{
    private DateTimeOffset _windowStartUtc = timeProvider.GetUtcNow();
    private int _windowFrames;
    private long _windowBytes;
    private int _lastFps = 12;
    private int _lastKilobytesPerSec = 230;

    public TransportRouteMode ActiveRouteMode { get; private set; } = TransportRouteMode.DirectPeerTls;

    public long TotalFrames { get; private set; }

    public long TotalBytes { get; private set; }

    public void SetRouteMode(TransportRouteMode routeMode) => ActiveRouteMode = routeMode;

    public void RecordFrame(int byteCount)
    {
        if (byteCount <= 0)
        {
            return;
        }

        TotalFrames++;
        TotalBytes += byteCount;
        _windowFrames++;
        _windowBytes += byteCount;
        RotateWindowIfElapsed();
    }

    public void RecordPayload(int byteCount)
    {
        if (byteCount <= 0)
        {
            return;
        }

        TotalBytes += byteCount;
        _windowBytes += byteCount;
        RotateWindowIfElapsed();
    }

    public SessionTelemetrySnapshot GetSnapshot()
    {
        RotateWindowIfElapsed();
        return new SessionTelemetrySnapshot(
            _lastFps,
            _lastKilobytesPerSec,
            TotalFrames,
            TotalBytes,
            ActiveRouteMode);
    }

    public void Reset()
    {
        _windowStartUtc = timeProvider.GetUtcNow();
        _windowFrames = 0;
        _windowBytes = 0;
        TotalFrames = 0;
        TotalBytes = 0;
    }

    private void RotateWindowIfElapsed()
    {
        var now = timeProvider.GetUtcNow();
        var elapsedSeconds = (now - _windowStartUtc).TotalSeconds;
        if (elapsedSeconds < 0.5)
        {
            return;
        }

        _lastFps = Math.Max(1, (int)Math.Round(_windowFrames / elapsedSeconds));
        _lastKilobytesPerSec = Math.Max(1, (int)Math.Round((_windowBytes / 1024.0) / elapsedSeconds));
        _windowStartUtc = now;
        _windowFrames = 0;
        _windowBytes = 0;
    }
}

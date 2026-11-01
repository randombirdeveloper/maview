namespace RemoteDesk.Transport;

public sealed class SessionTelemetryTracker(TimeProvider timeProvider)
{
    private readonly Lock _sync = new();
    private DateTimeOffset _windowStartUtc = timeProvider.GetUtcNow();
    private int _windowFrames;
    private long _windowBytes;
    private int _lastFps;
    private int _lastKilobytesPerSec;
    private int _lastCaptureDurationMs;
    private int _lastRenderDurationMs;
    private int _lastRttMs;
    private int _resolutionWidth;
    private int _resolutionHeight;

    public TransportRouteMode ActiveRouteMode { get; private set; } = TransportRouteMode.Loopback;

    public long TotalFrames { get; private set; }

    public long TotalBytes { get; private set; }

    public void SetRouteMode(TransportRouteMode routeMode)
    {
        lock (_sync)
        {
            ActiveRouteMode = routeMode;
        }
    }

    public void RecordTiming(int captureDurationMs, int renderDurationMs)
    {
        lock (_sync)
        {
            _lastCaptureDurationMs = Math.Max(0, captureDurationMs);
            _lastRenderDurationMs = Math.Max(0, renderDurationMs);
        }
    }

    public void RecordResolution(int width, int height)
    {
        lock (_sync)
        {
            _resolutionWidth = Math.Max(0, width);
            _resolutionHeight = Math.Max(0, height);
        }
    }

    public void RecordRtt(int rttMs)
    {
        lock (_sync)
        {
            _lastRttMs = Math.Max(0, rttMs);
        }
    }

    public void RecordFrame(int byteCount)
    {
        if (byteCount <= 0)
        {
            return;
        }

        lock (_sync)
        {
            TotalFrames++;
            TotalBytes += byteCount;
            _windowFrames++;
            _windowBytes += byteCount;
            RotateWindowIfElapsed();
        }
    }

    public void RecordPayload(int byteCount)
    {
        if (byteCount <= 0)
        {
            return;
        }

        lock (_sync)
        {
            TotalBytes += byteCount;
            _windowBytes += byteCount;
            RotateWindowIfElapsed();
        }
    }

    public SessionTelemetrySnapshot GetSnapshot()
    {
        lock (_sync)
        {
            RotateWindowIfElapsed();
            return new SessionTelemetrySnapshot(
                _lastFps,
                _lastKilobytesPerSec,
                TotalFrames,
                TotalBytes,
                ActiveRouteMode,
                _lastCaptureDurationMs,
                _lastRenderDurationMs,
                _lastRttMs,
                _resolutionWidth,
                _resolutionHeight);
        }
    }

    public void Reset()
    {
        lock (_sync)
        {
            _windowStartUtc = timeProvider.GetUtcNow();
            _windowFrames = 0;
            _windowBytes = 0;
            TotalFrames = 0;
            TotalBytes = 0;
            _lastFps = 0;
            _lastKilobytesPerSec = 0;
            _lastCaptureDurationMs = 0;
            _lastRenderDurationMs = 0;
            _lastRttMs = 0;
            _resolutionWidth = 0;
            _resolutionHeight = 0;
            ActiveRouteMode = TransportRouteMode.Loopback;
        }
    }

    private void RotateWindowIfElapsed()
    {
        var now = timeProvider.GetUtcNow();
        var elapsedSeconds = (now - _windowStartUtc).TotalSeconds;
        if (elapsedSeconds < 0.5)
        {
            return;
        }

        _lastFps = _windowFrames == 0 ? 0 : (int)Math.Round(_windowFrames / elapsedSeconds);
        _lastKilobytesPerSec = _windowBytes == 0 ? 0 : (int)Math.Round((_windowBytes / 1024.0) / elapsedSeconds);
        _windowStartUtc = now;
        _windowFrames = 0;
        _windowBytes = 0;
    }
}

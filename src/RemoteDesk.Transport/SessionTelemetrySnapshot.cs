namespace RemoteDesk.Transport;

public sealed record SessionTelemetrySnapshot(
    int Fps,
    int KilobytesPerSecond,
    long TotalFrames,
    long TotalBytes,
    TransportRouteMode RouteMode,
    int CaptureDurationMs = 0,
    int RenderDurationMs = 0,
    int RttMs = 0,
    int ResolutionWidth = 0,
    int ResolutionHeight = 0);

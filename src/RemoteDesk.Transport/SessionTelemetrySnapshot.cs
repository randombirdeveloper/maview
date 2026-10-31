namespace RemoteDesk.Transport;

public sealed record SessionTelemetrySnapshot(
    int Fps,
    int KilobytesPerSecond,
    long TotalFrames,
    long TotalBytes,
    TransportRouteMode RouteMode);

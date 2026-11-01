namespace RemoteDesk.Transport;

public sealed record WebSocketSignalingOptions(
    Uri ServerUri,
    bool EnforceTls13 = true);

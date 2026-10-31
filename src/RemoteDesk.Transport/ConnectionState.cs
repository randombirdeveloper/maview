namespace RemoteDesk.Transport;

public enum ConnectionState
{
    Disconnected = 0,
    Signaling = 1,
    Handshaking = 2,
    AwaitingConsent = 3,
    Connected = 4,
    Reconnecting = 5,
    Faulted = 6
}

namespace RemoteDesk.Transport.Streams;

public enum TransportPacketKind
{
    None = 0,
    HandshakeHello = 1,
    VideoFrame = 2,
    InputEvent = 3,
    ChatMessage = 4,
    FileChunk = 5,
    ControlState = 6,
    Heartbeat = 7,
    Disconnect = 8,
    CursorState = 9
}

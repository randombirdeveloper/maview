using RemoteDesk.Domain;

namespace RemoteDesk.Transport;

public sealed record SignalingMessage(
    string Kind,
    PeerId SourcePeer,
    PeerId TargetPeer)
{
    public string Payload { get; init; } = string.Empty;
}

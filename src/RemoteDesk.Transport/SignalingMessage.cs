using System.Globalization;
using System.Text;
using RemoteDesk.Domain;

namespace RemoteDesk.Transport;

public sealed record SignalingMessage(
    string Kind,
    PeerId SourcePeer,
    PeerId TargetPeer)
{
    public string Payload { get; init; } = string.Empty;

    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append(CultureInfo.InvariantCulture, $"Kind = {Kind}, SourcePeer = {SourcePeer}, TargetPeer = {TargetPeer}, Payload = [REDACTED]");
        return true;
    }
}

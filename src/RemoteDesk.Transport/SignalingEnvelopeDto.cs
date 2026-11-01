using System.Text.Json.Serialization;

namespace RemoteDesk.Transport;

internal sealed record SignalingEnvelopeDto
{
    [JsonPropertyName("kind")]
    public required string Kind { get; init; }

    [JsonPropertyName("sourcePeer")]
    public required string SourcePeer { get; init; }

    [JsonPropertyName("targetPeer")]
    public required string TargetPeer { get; init; }

    [JsonPropertyName("payload")]
    public string Payload { get; init; } = string.Empty;
}

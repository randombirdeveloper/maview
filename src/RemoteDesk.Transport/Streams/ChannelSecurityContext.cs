namespace RemoteDesk.Transport.Streams;

internal sealed record ChannelSecurityContext
{
    public required byte[] SendKey { get; init; }

    public required byte[] ReceiveKey { get; init; }

    public byte SendDirection { get; init; } = 1;

    public byte ExpectedReceiveDirection { get; init; } = 2;
}

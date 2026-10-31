namespace RemoteDesk.Transport.Streams;

public sealed record TransportPacket(
    TransportPacketKind Kind,
    int SequenceNumber,
    ReadOnlyMemory<byte> Payload);

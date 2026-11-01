using System.Buffers.Binary;
using RemoteDesk.Transport.Streams;

namespace RemoteDesk.Transport.Codecs;

public static class PacketFrameCodec
{
    public const int HeaderSize = 9;
    public const int MaxPayloadSize = 16 * 1024 * 1024;

    public static byte[] Encode(TransportPacket packet)
    {
        ArgumentNullException.ThrowIfNull(packet);
        if (packet.Payload.Length > MaxPayloadSize)
        {
            throw new ArgumentException("Packet payload exceeds maximum allowed size.", nameof(packet));
        }

        var payloadSpan = packet.Payload.Span;
        var buffer = new byte[HeaderSize + payloadSpan.Length];
        buffer[0] = (byte)packet.Kind;
        BinaryPrimitives.WriteInt32BigEndian(buffer.AsSpan(1, 4), packet.SequenceNumber);
        BinaryPrimitives.WriteInt32BigEndian(buffer.AsSpan(5, 4), payloadSpan.Length);
        payloadSpan.CopyTo(buffer.AsSpan(HeaderSize));
        return buffer;
    }

    public static TransportPacket Decode(ReadOnlyMemory<byte> frame)
    {
        if (frame.Length < HeaderSize)
        {
            throw new InvalidDataException("Transport frame is shorter than header size.");
        }

        var span = frame.Span;
        var kind = (TransportPacketKind)span[0];
        if (!Enum.IsDefined(kind))
        {
            throw new InvalidDataException("Unknown transport packet kind.");
        }

        var sequence = BinaryPrimitives.ReadInt32BigEndian(span.Slice(1, 4));
        var length = BinaryPrimitives.ReadInt32BigEndian(span.Slice(5, 4));
        if (length < 0 || length > MaxPayloadSize || length != frame.Length - HeaderSize)
        {
            throw new InvalidDataException("Transport frame payload length is invalid.");
        }

        return new TransportPacket(kind, sequence, frame.Slice(HeaderSize, length));
    }
}

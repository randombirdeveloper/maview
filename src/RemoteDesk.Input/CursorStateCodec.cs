using System.Buffers.Binary;

namespace RemoteDesk.Input;

public static class CursorStateCodec
{
    public const int PayloadSize = 18;

    public static byte[] Encode(RemoteCursorState state)
    {
        var buffer = new byte[PayloadSize];
        buffer[0] = (byte)(state.IsVisible ? 1 : 0);
        BinaryPrimitives.WriteInt32BigEndian(buffer.AsSpan(1, 4), state.ScreenX);
        BinaryPrimitives.WriteInt32BigEndian(buffer.AsSpan(5, 4), state.ScreenY);
        BinaryPrimitives.WriteInt32BigEndian(buffer.AsSpan(9, 4), state.HotspotX);
        BinaryPrimitives.WriteInt32BigEndian(buffer.AsSpan(13, 4), state.HotspotY);
        buffer[17] = (byte)state.ShapeKind;
        return buffer;
    }

    public static RemoteCursorState Decode(ReadOnlySpan<byte> payload)
    {
        if (payload.Length < PayloadSize)
        {
            return RemoteCursorState.Hidden;
        }

        var isVisible = payload[0] == 1;
        var x = BinaryPrimitives.ReadInt32BigEndian(payload.Slice(1, 4));
        var y = BinaryPrimitives.ReadInt32BigEndian(payload.Slice(5, 4));
        var hx = BinaryPrimitives.ReadInt32BigEndian(payload.Slice(9, 4));
        var hy = BinaryPrimitives.ReadInt32BigEndian(payload.Slice(13, 4));
        var kind = Enum.IsDefined((CursorShapeKind)payload[17]) ? (CursorShapeKind)payload[17] : CursorShapeKind.Arrow;
        return new RemoteCursorState(isVisible, x, y, hx, hy, kind);
    }
}

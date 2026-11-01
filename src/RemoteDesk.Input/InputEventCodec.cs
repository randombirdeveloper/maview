using System.Buffers.Binary;

namespace RemoteDesk.Input;

public static class InputEventCodec
{
    private const int PayloadSize = 30;

    public static byte[] Encode(InputEvent inputEvent)
    {
        ArgumentNullException.ThrowIfNull(inputEvent);
        var buffer = new byte[PayloadSize];
        buffer[0] = (byte)inputEvent.ActionKind;
        BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan(1, 4), inputEvent.X);
        BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan(5, 4), inputEvent.Y);
        BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan(9, 4), inputEvent.KeyCode);
        BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan(13, 4), inputEvent.WheelDelta);
        BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan(17, 4), inputEvent.CharacterCode);
        buffer[21] = (byte)((inputEvent.IsShiftDown ? 1 : 0) | (inputEvent.IsControlDown ? 2 : 0));
        BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan(22, 4), inputEvent.ViewportWidth);
        BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan(26, 4), inputEvent.ViewportHeight);
        return buffer;
    }

    public static InputEvent Decode(ReadOnlySpan<byte> span)
    {
        if (span.Length < PayloadSize)
        {
            return new InputEvent(0, 0, 0);
        }

        var kind = (InputActionKind)span[0];
        var x = BinaryPrimitives.ReadInt32LittleEndian(span.Slice(1, 4));
        var y = BinaryPrimitives.ReadInt32LittleEndian(span.Slice(5, 4));
        var keyCode = BinaryPrimitives.ReadInt32LittleEndian(span.Slice(9, 4));
        var wheelDelta = BinaryPrimitives.ReadInt32LittleEndian(span.Slice(13, 4));
        var charCode = BinaryPrimitives.ReadInt32LittleEndian(span.Slice(17, 4));
        var flags = span[21];
        var vpWidth = BinaryPrimitives.ReadInt32LittleEndian(span.Slice(22, 4));
        var vpHeight = BinaryPrimitives.ReadInt32LittleEndian(span.Slice(26, 4));

        return new InputEvent(x, y, keyCode)
        {
            ActionKind = kind,
            WheelDelta = wheelDelta,
            CharacterCode = charCode,
            IsShiftDown = (flags & 1) != 0,
            IsControlDown = (flags & 2) != 0,
            ViewportWidth = vpWidth > 0 ? vpWidth : 1280,
            ViewportHeight = vpHeight > 0 ? vpHeight : 720
        };
    }
}

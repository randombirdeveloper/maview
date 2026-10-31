using System.Buffers;

namespace RemoteDesk.Capture;

public sealed class FramePool
{
    private int _activeBufferCount;

    public int ActiveBufferCount => Volatile.Read(ref _activeBufferCount);

    public FrameLease Rent(int byteLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(byteLength);
        var rented = ArrayPool<byte>.Shared.Rent(byteLength);
        Interlocked.Increment(ref _activeBufferCount);
        var shared = new SharedFrameBuffer(
            rented,
            byteLength,
            () => Interlocked.Decrement(ref _activeBufferCount));
        return new FrameLease(shared);
    }
}

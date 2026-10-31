using System.Buffers;

namespace RemoteDesk.Capture;

internal sealed class SharedFrameBuffer(byte[] buffer, int byteLength, Action onReturned)
{
    private int _refCount = 1;

    public Memory<byte> Memory => buffer.AsMemory(0, byteLength);

    public void Retain()
    {
        if (Interlocked.Increment(ref _refCount) <= 1)
        {
            Interlocked.Decrement(ref _refCount);
            throw new ObjectDisposedException(nameof(SharedFrameBuffer));
        }
    }

    public void Release()
    {
        if (Interlocked.Decrement(ref _refCount) == 0)
        {
            ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
            onReturned();
        }
    }
}

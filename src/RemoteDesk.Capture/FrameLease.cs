using RemoteDesk.Infrastructure;

namespace RemoteDesk.Capture;

public sealed class FrameLease : DisposableBase
{
    private readonly SharedFrameBuffer _sharedBuffer;

    internal FrameLease(SharedFrameBuffer sharedBuffer)
    {
        ArgumentNullException.ThrowIfNull(sharedBuffer);
        _sharedBuffer = sharedBuffer;
    }

    public Memory<byte> Memory
    {
        get
        {
            ThrowIfDisposed();
            return _sharedBuffer.Memory;
        }
    }

    public FrameLease Share()
    {
        ThrowIfDisposed();
        _sharedBuffer.Retain();
        return new FrameLease(_sharedBuffer);
    }

    protected override void DisposeManaged() => _sharedBuffer.Release();
}

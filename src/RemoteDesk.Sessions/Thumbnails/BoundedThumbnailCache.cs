using RemoteDesk.Domain;
using RemoteDesk.Infrastructure;

namespace RemoteDesk.Sessions.Thumbnails;

public sealed class BoundedThumbnailCache(int maxBytes) : DisposableBase
{
    private readonly Dictionary<SessionId, DecodedThumbnailItem> _entries = [];
    private readonly LinkedList<SessionId> _lruOrder = new();

    public int CurrentBytes { get; private set; }

    public void CacheThumbnail(
        SessionId sessionId,
        int byteLength,
        Action? onDisposed = null)
    {
        ThrowIfDisposed();
        RemoveAndDispose(sessionId);
        EvictUntilFits(byteLength);
        var item = new DecodedThumbnailItem(sessionId, byteLength, onDisposed);
        _entries[sessionId] = item;
        _lruOrder.AddFirst(sessionId);
        CurrentBytes += byteLength;
    }

    public bool TryTouch(SessionId sessionId)
    {
        ThrowIfDisposed();
        if (!_entries.ContainsKey(sessionId))
        {
            return false;
        }

        _lruOrder.Remove(sessionId);
        _lruOrder.AddFirst(sessionId);
        return true;
    }

    protected override void DisposeManaged()
    {
        foreach (var item in _entries.Values)
        {
            item.Dispose();
        }

        _entries.Clear();
        _lruOrder.Clear();
        CurrentBytes = 0;
    }

    private void EvictUntilFits(int incomingBytes)
    {
        while (_lruOrder.Last is not null && CurrentBytes + incomingBytes > maxBytes)
        {
            RemoveAndDispose(_lruOrder.Last.Value);
        }
    }

    private void RemoveAndDispose(SessionId sessionId)
    {
        if (_entries.Remove(sessionId, out var removed))
        {
            _lruOrder.Remove(sessionId);
            CurrentBytes -= removed.ByteLength;
            removed.Dispose();
        }
    }
}

using System.Collections.Concurrent;
using RemoteDesk.Domain;

namespace RemoteDesk.Security.Indicator;

internal sealed class SessionIndicatorService : ISessionIndicator
{
    private readonly ConcurrentDictionary<SessionId, PeerName> _activeSessions = new();

    public bool IsVisible => !_activeSessions.IsEmpty;

    public SessionId? ActiveSessionId =>
        _activeSessions.IsEmpty ? null : _activeSessions.Keys.FirstOrDefault();

    public PeerName? ActivePeerName =>
        _activeSessions.IsEmpty ? null : _activeSessions.Values.FirstOrDefault();

    public void Activate(SessionId sessionId, PeerName peerName)
    {
        _activeSessions[sessionId] = peerName;
    }

    public void Deactivate(SessionId sessionId)
    {
        _activeSessions.TryRemove(sessionId, out _);
    }
}

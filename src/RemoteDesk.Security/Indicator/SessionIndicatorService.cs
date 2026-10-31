using RemoteDesk.Domain;

namespace RemoteDesk.Security.Indicator;

internal sealed class SessionIndicatorService : ISessionIndicator
{
    public bool IsVisible => ActiveSessionId is not null;

    public SessionId? ActiveSessionId { get; private set; }

    public PeerName? ActivePeerName { get; private set; }

    public void Activate(SessionId sessionId, PeerName peerName)
    {
        ActiveSessionId = sessionId;
        ActivePeerName = peerName;
    }

    public void Deactivate(SessionId sessionId)
    {
        if (ActiveSessionId == sessionId)
        {
            ActiveSessionId = null;
            ActivePeerName = null;
        }
    }
}

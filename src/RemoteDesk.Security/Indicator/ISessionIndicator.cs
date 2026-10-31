using RemoteDesk.Domain;

namespace RemoteDesk.Security.Indicator;

public interface ISessionIndicator
{
    bool IsVisible { get; }

    SessionId? ActiveSessionId { get; }

    PeerName? ActivePeerName { get; }

    void Activate(SessionId sessionId, PeerName peerName);

    void Deactivate(SessionId sessionId);
}

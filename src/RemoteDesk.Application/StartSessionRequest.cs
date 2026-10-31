using RemoteDesk.Domain;

namespace RemoteDesk.Application;

public sealed record StartSessionRequest(
    PeerIdentity Peer,
    SessionDirection Direction,
    SessionAccessLevel RequestedAccess)
{
    public string? PairingCode { get; init; }
}

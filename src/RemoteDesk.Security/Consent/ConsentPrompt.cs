using RemoteDesk.Domain;

namespace RemoteDesk.Security.Consent;

public sealed record ConsentPrompt(
    PeerIdentity Peer,
    SessionAccessLevel RequestedAccess,
    DateTimeOffset RequestedAtUtc);

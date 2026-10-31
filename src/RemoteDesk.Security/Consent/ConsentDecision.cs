using RemoteDesk.Domain;

namespace RemoteDesk.Security.Consent;

public sealed record ConsentDecision(
    bool IsGranted,
    SessionAccessLevel GrantedAccess,
    DateTimeOffset DecidedAtUtc);

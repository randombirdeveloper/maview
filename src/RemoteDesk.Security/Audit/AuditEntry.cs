using RemoteDesk.Domain;

namespace RemoteDesk.Security.Audit;

public sealed record AuditEntry(
    DateTimeOffset TimestampUtc,
    AuditAction Action,
    PeerId PeerId,
    SessionId? SessionId,
    SessionAccessLevel? Access = null,
    string? Reason = null);

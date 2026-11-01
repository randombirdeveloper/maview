using RemoteDesk.Domain;

namespace RemoteDesk.Security.Audit;

internal sealed record AuditEntryDto(
    DateTimeOffset TimestampUtc,
    AuditAction Action,
    string PeerId,
    Guid? SessionId,
    SessionAccessLevel? Access,
    string? Reason)
{
    public AuditEntry ToEntry() => new(
        TimestampUtc,
        Action,
        new PeerId(PeerId ?? string.Empty),
        SessionId.HasValue ? new SessionId(SessionId.Value) : null,
        Access,
        Reason);

    public static AuditEntryDto FromEntry(AuditEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return new(
            entry.TimestampUtc,
            entry.Action,
            entry.PeerId.Value,
            entry.SessionId?.Value,
            entry.Access,
            entry.Reason);
    }
}

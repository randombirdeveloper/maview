namespace RemoteDesk.Security.Audit;

public interface IAuditLog
{
    Task WriteAsync(AuditEntry entry, CancellationToken cancellationToken);

    Task<IReadOnlyList<AuditEntry>> ReadAllAsync(CancellationToken cancellationToken);
}

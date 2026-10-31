using RemoteDesk.Domain;

namespace RemoteDesk.Sessions.Abstractions;

public interface ISessionCatalog
{
    Task<IReadOnlyList<SessionRecord>> ListAsync(CancellationToken cancellationToken);

    Task<SessionRecord?> GetByIdAsync(SessionId sessionId, CancellationToken cancellationToken);

    Task DeleteAsync(SessionId sessionId, CancellationToken cancellationToken);
}

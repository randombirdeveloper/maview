using RemoteDesk.Domain;

namespace RemoteDesk.Application;

public interface ISessionRepository
{
    Task SaveAsync(SessionRecord session, CancellationToken cancellationToken);

    Task<SessionRecord?> GetByIdAsync(SessionId sessionId, CancellationToken cancellationToken);

    Task<IReadOnlyList<SessionRecord>> GetAllAsync(CancellationToken cancellationToken);

    Task DeleteAsync(SessionId sessionId, CancellationToken cancellationToken);
}

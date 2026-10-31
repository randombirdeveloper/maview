using RemoteDesk.Application;
using RemoteDesk.Domain;
using RemoteDesk.Sessions.Abstractions;

namespace RemoteDesk.Sessions.Catalog;

internal sealed class SessionCatalog(
    ISessionRepository repository,
    IThumbnailStore thumbnailStore) : ISessionCatalog
{
    public async Task<IReadOnlyList<SessionRecord>> ListAsync(CancellationToken cancellationToken)
    {
        var all = await repository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        return all
            .OrderByDescending(s => s.EndedAt ?? s.StartedAt)
            .ThenByDescending(s => s.Id)
            .ToList();
    }

    public Task<SessionRecord?> GetByIdAsync(SessionId sessionId, CancellationToken cancellationToken) =>
        repository.GetByIdAsync(sessionId, cancellationToken);

    public async Task DeleteAsync(SessionId sessionId, CancellationToken cancellationToken)
    {
        thumbnailStore.Delete(sessionId);
        await repository.DeleteAsync(sessionId, cancellationToken).ConfigureAwait(false);
    }
}

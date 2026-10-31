using RemoteDesk.Application;
using RemoteDesk.Sessions.Abstractions;

namespace RemoteDesk.Sessions.Retention;

internal sealed class RetentionSweeper(
    ISessionRepository repository,
    ISessionCatalog catalog,
    TimeProvider timeProvider)
{
    public async Task<int> SweepExpiredAsync(
        RetentionPolicy policy,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(policy);
        var cutoff = timeProvider.GetUtcNow() - policy.MaxAge;
        var all = await repository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var expired = all
            .Where(s => !s.IsActive && s.EndedAt <= cutoff)
            .Select(s => s.Id)
            .ToList();

        foreach (var id in expired)
        {
            await catalog.DeleteAsync(id, cancellationToken).ConfigureAwait(false);
        }

        return expired.Count;
    }
}

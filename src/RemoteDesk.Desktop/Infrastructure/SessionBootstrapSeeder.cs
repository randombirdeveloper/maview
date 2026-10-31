using RemoteDesk.Domain;
using RemoteDesk.Security.Audit;
using RemoteDesk.Sessions.Retention;

namespace RemoteDesk.Desktop.Infrastructure;

internal sealed class SessionBootstrapSeeder(DesktopAppServices services)
{
    private static readonly (string Name, string Id, SessionDirection Direction, int MinutesAgo, int DurationMin)[] Samples =
    [
        ("Workstation-PRO", "739 104 825", SessionDirection.Outgoing, 25, 42),
        ("Design-Studio-X1", "518 209 441", SessionDirection.Incoming, 140, 18),
        ("Production-Node", "309 884 112", SessionDirection.Outgoing, 360, 9)
    ];

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await services.ExtensionBootstrapper.EnsureLoadedAsync(cancellationToken).ConfigureAwait(true);
        await services.RetentionSweeper.SweepExpiredAsync(RetentionPolicy.Default, cancellationToken).ConfigureAwait(true);
        var existing = await services.SessionCatalog.ListAsync(cancellationToken).ConfigureAwait(true);
        if (existing.Count > 0)
        {
            await CloseOrphanedSessionsAsync(existing, cancellationToken).ConfigureAwait(true);
            return;
        }

        await SeedInitialSessionsAsync(cancellationToken).ConfigureAwait(true);
    }

    private async Task CloseOrphanedSessionsAsync(
        IReadOnlyList<SessionRecord> existing,
        CancellationToken cancellationToken)
    {
        var now = services.TimeProvider.GetUtcNow();
        foreach (var session in existing)
        {
            if (session.IsActive && services.SessionIndicator.ActivePeerName is null)
            {
                session.End(now);
                await services.SessionRepository.SaveAsync(session, cancellationToken).ConfigureAwait(true);
            }
        }
    }

    private async Task SeedInitialSessionsAsync(CancellationToken cancellationToken)
    {
        var now = services.TimeProvider.GetUtcNow();
        foreach (var sample in Samples)
        {
            await CreateSeedSessionAsync(sample, now, cancellationToken).ConfigureAwait(true);
        }
    }

    private async Task CreateSeedSessionAsync(
        (string Name, string Id, SessionDirection Direction, int MinutesAgo, int DurationMin) sample,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var startedAt = now.AddMinutes(-sample.MinutesAgo - sample.DurationMin);
        var endedAt = startedAt.AddMinutes(sample.DurationMin);
        var peer = new PeerIdentity(new PeerId(sample.Id), new PeerName(sample.Name));
        var session = SessionRecord.Start(peer, sample.Direction, startedAt);
        using var frame = await services.FrameSource.CaptureFrameAsync(session.Id, cancellationToken).ConfigureAwait(true);
        var thumb = await services.ThumbnailStore.SaveAsync(session.Id, frame.Memory, cancellationToken).ConfigureAwait(true);
        services.ThumbnailCache.CacheThumbnail(session.Id, frame.Memory.Length);
        session.AttachThumbnail(thumb);
        session.End(endedAt);
        await services.SessionRepository.SaveAsync(session, cancellationToken).ConfigureAwait(true);
        await WriteSeedAuditEntriesAsync(session, startedAt, endedAt).ConfigureAwait(true);
    }

    private async Task WriteSeedAuditEntriesAsync(
        SessionRecord session,
        DateTimeOffset startedAt,
        DateTimeOffset endedAt)
    {
        var startEntry = new AuditEntry(startedAt, AuditAction.SessionStarted, session.Peer.Id, session.Id);
        var endEntry = new AuditEntry(endedAt, AuditAction.SessionEnded, session.Peer.Id, session.Id);
        await services.AuditLog.WriteAsync(startEntry, CancellationToken.None).ConfigureAwait(true);
        await services.AuditLog.WriteAsync(endEntry, CancellationToken.None).ConfigureAwait(true);
    }
}

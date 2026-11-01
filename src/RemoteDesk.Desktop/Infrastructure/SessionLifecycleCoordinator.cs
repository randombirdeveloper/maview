using RemoteDesk.Application;
using RemoteDesk.Domain;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Security.Audit;
using RemoteDesk.Security.Pairing;

namespace RemoteDesk.Desktop.Infrastructure;

internal sealed class SessionLifecycleCoordinator(
    DesktopAppServices services,
    SessionTransportCoordinator transport)
{
    public bool WasLockedOnLastDisconnect { get; private set; }

    public async Task<SessionRecord> EstablishSessionAsync(
        StartSessionRequest request,
        PairingCode pairingCode,
        CancellationToken cancellationToken)
    {
        if (!services.PairingValidator.IsLockedOut && services.PairingValidator.ActiveCode is null)
        {
            services.PairingValidator.Issue(pairingCode);
        }

        var session = await services.StartSessionHandler.HandleAsync(request, cancellationToken).ConfigureAwait(true);
        await transport.EstablishEncryptedLinkAsync(request.Peer.Id, cancellationToken).ConfigureAwait(true);
        services.PairingValidator.Issue(pairingCode);
        await CaptureSnapshotIfEnabledAsync(session, cancellationToken).ConfigureAwait(true);
        return session;
    }

    public async Task FinalizeSessionAsync(SessionRecord session, CancellationToken cancellationToken)
    {
        WasLockedOnLastDisconnect = services.Preferences.GetFlag(SettingsKeys.SecurityLockOnEnd, false);
        if (WasLockedOnLastDisconnect)
        {
            _ = await transport.ExchangeMessageAsync(session, "LOCK:WORKSTATION", cancellationToken).ConfigureAwait(true);
        }

        await transport.CloseEncryptedLinkAsync().ConfigureAwait(true);
        session.End(services.TimeProvider.GetUtcNow());
        services.ConsentGate.Revoke(session.Id);
        services.SessionIndicator.Deactivate(session.Id);
        await services.SessionRepository.SaveAsync(session, cancellationToken).ConfigureAwait(true);
        await WriteAuditAsync(AuditAction.ConsentRevoked, session, null, cancellationToken).ConfigureAwait(true);
        await WriteAuditAsync(AuditAction.SessionEnded, session, null, cancellationToken).ConfigureAwait(true);
    }

    public async Task CaptureSnapshotIfEnabledAsync(SessionRecord session, CancellationToken cancellationToken)
    {
        if (services.Preferences.GetFlag(CommonKeys.OptionCaptureThumbnail, true))
        {
            await CaptureSnapshotCoreAsync(session, cancellationToken).ConfigureAwait(true);
        }
    }

    public async Task CaptureSnapshotCoreAsync(SessionRecord session, CancellationToken cancellationToken)
    {
        using var lease = await services.FrameSource.CaptureFrameAsync(session.Id, cancellationToken).ConfigureAwait(true);
        var thumb = await services.ThumbnailStore.SaveAsync(session.Id, lease.Memory, cancellationToken).ConfigureAwait(true);
        services.ThumbnailCache.CacheThumbnail(session.Id, lease.Memory.Length);
        session.AttachThumbnail(thumb);
        await services.SessionRepository.SaveAsync(session, cancellationToken).ConfigureAwait(true);
    }

    private Task WriteAuditAsync(AuditAction action, SessionRecord session, SessionAccessLevel? access, CancellationToken cancellationToken)
    {
        var entry = new AuditEntry(services.TimeProvider.GetUtcNow(), action, session.Peer.Id, session.Id, access);
        return services.AuditLog.WriteAsync(entry, CancellationToken.None);
    }
}

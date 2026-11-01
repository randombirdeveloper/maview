using RemoteDesk.Domain;
using RemoteDesk.Input;
using RemoteDesk.Security.Audit;

namespace RemoteDesk.Desktop.Infrastructure;

internal sealed class SessionActionCoordinator(
    DesktopAppServices services,
    SessionTransportCoordinator transport)
{
    public async Task<bool> ExecuteSpecialActionAsync(
        SessionRecord? activeSession,
        SpecialKeyAction action,
        CancellationToken cancellationToken)
    {
        if (activeSession is null || !services.InputInjector.TryInjectSpecialAction(activeSession.Id, action))
        {
            return false;
        }

        if (transport.HasActiveChannel)
        {
            await transport.SendSpecialActionAsync(action, cancellationToken).ConfigureAwait(true);
        }

        var entry = new AuditEntry(services.TimeProvider.GetUtcNow(), AuditAction.PermissionChanged, activeSession.Peer.Id, activeSession.Id);
        await services.AuditLog.WriteAsync(entry, cancellationToken).ConfigureAwait(true);
        return true;
    }

    public Task<string> ExchangeMessageAsync(SessionRecord? activeSession, string message, CancellationToken cancellationToken) =>
        transport.ExchangeMessageAsync(activeSession, message, cancellationToken);

    public Task<string> SyncClipboardAsync(SessionRecord? activeSession, string clipboardText, CancellationToken cancellationToken) =>
        transport.ExchangeMessageAsync(activeSession, $"CLIP:{clipboardText}", cancellationToken);
}

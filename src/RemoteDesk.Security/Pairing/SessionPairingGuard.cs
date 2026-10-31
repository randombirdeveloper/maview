using RemoteDesk.Application;
using RemoteDesk.Domain;
using RemoteDesk.Security.Audit;
using RemoteDesk.Security.Consent;

namespace RemoteDesk.Security.Pairing;

public sealed class SessionPairingGuard(
    PairingCodeValidator validator,
    UnattendedAccessPolicy policy,
    IAuditLog auditLog,
    TimeProvider timeProvider)
{
    public void EnsureValidTarget(StartSessionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Direction == SessionDirection.Outgoing && request.Peer.Id == policy.LocalPeerId)
        {
            throw new SelfConnectionException(request.Peer.Id);
        }
    }

    public async Task ValidatePairingAsync(StartSessionRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var requiresCode = policy.RequiresPairingCodeFor(request.Peer.Id);
        if (!requiresCode && string.IsNullOrWhiteSpace(request.PairingCode))
        {
            return;
        }

        if (validator.TryRedeem(request.PairingCode))
        {
            return;
        }

        var entry = new AuditEntry(
            timeProvider.GetUtcNow(),
            AuditAction.PairingCodeFailed,
            request.Peer.Id,
            null);
        await auditLog.WriteAsync(entry, cancellationToken).ConfigureAwait(false);
        throw new InvalidPairingCodeException(request.Peer.Id, validator.IsLockedOut);
    }
}

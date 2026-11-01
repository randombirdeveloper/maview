using RemoteDesk.Application;
using RemoteDesk.Domain;
using RemoteDesk.Security.Audit;
using RemoteDesk.Security.Consent;
using RemoteDesk.Security.Indicator;
using RemoteDesk.Security.Pairing;

namespace RemoteDesk.Security;

internal sealed class StartSessionHandler(
    IConsentGate consentGate,
    ISessionIndicator indicator,
    ISessionRepository repository,
    IAuditLog auditLog,
    TimeProvider timeProvider) : SessionHandlerBase<StartSessionRequest, SessionRecord, SessionAccessLevel>, IStartSessionHandler
{
    public SessionPairingGuard? PairingGuard { get; init; }

    protected override void Validate(StartSessionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.RequestedAccess == SessionAccessLevel.None)
        {
            throw new ArgumentException("Requested access level cannot be None.", nameof(request));
        }

        PairingGuard?.EnsureValidTarget(request);
    }

    protected override async Task<SessionAccessLevel> AuthorizeAsync(StartSessionRequest request, CancellationToken cancellationToken)
    {
        if (PairingGuard is not null)
        {
            await PairingGuard.ValidatePairingAsync(request, cancellationToken).ConfigureAwait(false);
        }

        var prompt = new ConsentPrompt(request.Peer, request.RequestedAccess, timeProvider.GetUtcNow());
        var decision = await consentGate.RequestConsentAsync(prompt, cancellationToken).ConfigureAwait(false);
        if (!decision.IsGranted || decision.GrantedAccess == SessionAccessLevel.None)
        {
            await WriteConsentAuditAsync(AuditAction.ConsentDenied, request.Peer.Id, null, cancellationToken).ConfigureAwait(false);
            throw new ConsentDeniedException(request.Peer.Id);
        }

        await WriteConsentAuditAsync(AuditAction.ConsentGranted, request.Peer.Id, decision.GrantedAccess, cancellationToken).ConfigureAwait(false);
        return decision.GrantedAccess;
    }

    private Task WriteConsentAuditAsync(AuditAction action, PeerId peerId, SessionAccessLevel? access, CancellationToken cancellationToken) =>
        auditLog.WriteAsync(new AuditEntry(timeProvider.GetUtcNow(), action, peerId, null, access), CancellationToken.None);

    protected override async Task<SessionRecord> ExecuteAsync(StartSessionRequest request, SessionAccessLevel auth, CancellationToken cancellationToken)
    {
        var session = SessionRecord.Start(request.Peer, request.Direction, timeProvider.GetUtcNow());
        consentGate.RegisterSession(session.Id, auth);
        indicator.Activate(session.Id, request.Peer.Name);
        await repository.SaveAsync(session, cancellationToken).ConfigureAwait(false);
        return session;
    }

    protected override Task CompensateAsync(StartSessionRequest request, SessionAccessLevel auth, CancellationToken cancellationToken)
    {
        if (indicator.ActivePeerName == request.Peer.Name && indicator.ActiveSessionId.HasValue)
        {
            consentGate.Revoke(indicator.ActiveSessionId.Value);
            indicator.Deactivate(indicator.ActiveSessionId.Value);
        }

        return Task.CompletedTask;
    }

    protected override Task AuditAsync(StartSessionRequest request, SessionRecord result, CancellationToken cancellationToken)
    {
        var entry = new AuditEntry(timeProvider.GetUtcNow(), AuditAction.SessionStarted, request.Peer.Id, result.Id);
        return auditLog.WriteAsync(entry, CancellationToken.None);
    }
}

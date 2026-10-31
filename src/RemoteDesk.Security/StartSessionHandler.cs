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
    TimeProvider timeProvider) : SessionHandlerBase<StartSessionRequest, SessionRecord>, IStartSessionHandler
{
    private SessionAccessLevel _grantedAccess = SessionAccessLevel.None;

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

    protected override async Task AuthorizeAsync(StartSessionRequest request, CancellationToken cancellationToken)
    {
        if (PairingGuard is not null)
        {
            await PairingGuard.ValidatePairingAsync(request, cancellationToken).ConfigureAwait(false);
        }

        var now = timeProvider.GetUtcNow();
        var prompt = new ConsentPrompt(request.Peer, request.RequestedAccess, now);
        var decision = await consentGate.RequestConsentAsync(prompt, cancellationToken).ConfigureAwait(false);
        if (!decision.IsGranted || decision.GrantedAccess == SessionAccessLevel.None)
        {
            var deniedEntry = new AuditEntry(now, AuditAction.ConsentDenied, request.Peer.Id, null);
            await auditLog.WriteAsync(deniedEntry, cancellationToken).ConfigureAwait(false);
            throw new ConsentDeniedException(request.Peer.Id);
        }

        _grantedAccess = decision.GrantedAccess;
    }

    protected override async Task<SessionRecord> ExecuteAsync(StartSessionRequest request, CancellationToken cancellationToken)
    {
        var session = SessionRecord.Start(request.Peer, request.Direction, timeProvider.GetUtcNow());
        consentGate.RegisterSession(session.Id, _grantedAccess);
        indicator.Activate(session.Id, request.Peer.Name);
        await repository.SaveAsync(session, cancellationToken).ConfigureAwait(false);
        return session;
    }

    protected override Task AuditAsync(StartSessionRequest request, SessionRecord result, CancellationToken cancellationToken)
    {
        var entry = new AuditEntry(timeProvider.GetUtcNow(), AuditAction.SessionStarted, request.Peer.Id, result.Id);
        return auditLog.WriteAsync(entry, cancellationToken);
    }
}

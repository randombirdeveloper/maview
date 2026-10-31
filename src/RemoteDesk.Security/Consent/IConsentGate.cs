using RemoteDesk.Domain;

namespace RemoteDesk.Security.Consent;

public interface IConsentGate
{
    Task<ConsentDecision> RequestConsentAsync(ConsentPrompt prompt, CancellationToken cancellationToken);

    bool IsGranted(SessionId sessionId);

    SessionAccessLevel GetGrantedAccess(SessionId sessionId);

    void RegisterSession(SessionId sessionId, SessionAccessLevel grantedAccess);

    void Revoke(SessionId sessionId);
}

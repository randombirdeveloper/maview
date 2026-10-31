using System.Collections.Concurrent;
using RemoteDesk.Domain;

namespace RemoteDesk.Security.Consent;

internal sealed class InteractiveConsentGate(
    Func<ConsentPrompt, CancellationToken, Task<ConsentDecision>> promptCallback,
    UnattendedAccessPolicy unattendedPolicy,
    TimeProvider timeProvider) : IConsentGate
{
    private readonly ConcurrentDictionary<SessionId, SessionAccessLevel> _activeGrants = new();

    public Task<ConsentDecision> RequestConsentAsync(ConsentPrompt prompt, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        if (unattendedPolicy.CanAutoApprove(prompt.Peer.Id))
        {
            return Task.FromResult(new ConsentDecision(
                IsGranted: true,
                unattendedPolicy.DefaultAccessLevel,
                timeProvider.GetUtcNow()));
        }

        return promptCallback(prompt, cancellationToken);
    }

    public bool IsGranted(SessionId sessionId) =>
        _activeGrants.TryGetValue(sessionId, out var level) && level != SessionAccessLevel.None;

    public SessionAccessLevel GetGrantedAccess(SessionId sessionId) =>
        _activeGrants.TryGetValue(sessionId, out var level) ? level : SessionAccessLevel.None;

    public void RegisterSession(SessionId sessionId, SessionAccessLevel grantedAccess)
    {
        if (grantedAccess == SessionAccessLevel.None)
        {
            throw new ArgumentException("Granted access level cannot be None.", nameof(grantedAccess));
        }

        _activeGrants[sessionId] = grantedAccess;
    }

    public void Revoke(SessionId sessionId) =>
        _activeGrants.TryRemove(sessionId, out _);
}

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
            var allowedAccess = ClampAccess(prompt.RequestedAccess, unattendedPolicy.DefaultAccessLevel);
            return Task.FromResult(new ConsentDecision(
                IsGranted: true,
                allowedAccess,
                timeProvider.GetUtcNow()));
        }

        return RequestInteractiveConsentAsync(prompt, cancellationToken);
    }

    private async Task<ConsentDecision> RequestInteractiveConsentAsync(ConsentPrompt prompt, CancellationToken cancellationToken)
    {
        try
        {
            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);
            var decision = await promptCallback(prompt, linkedCts.Token).ConfigureAwait(false);
            if (!decision.IsGranted)
            {
                return new ConsentDecision(false, SessionAccessLevel.None, timeProvider.GetUtcNow());
            }

            var allowedAccess = ClampAccess(prompt.RequestedAccess, decision.GrantedAccess);
            return new ConsentDecision(true, allowedAccess, decision.DecidedAtUtc);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new ConsentDecision(false, SessionAccessLevel.None, timeProvider.GetUtcNow());
        }
        catch (TimeoutException)
        {
            return new ConsentDecision(false, SessionAccessLevel.None, timeProvider.GetUtcNow());
        }
    }

    private static SessionAccessLevel ClampAccess(SessionAccessLevel requested, SessionAccessLevel granted) =>
        (requested == SessionAccessLevel.ViewOnly || granted == SessionAccessLevel.ViewOnly)
            ? SessionAccessLevel.ViewOnly
            : SessionAccessLevel.FullControl;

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

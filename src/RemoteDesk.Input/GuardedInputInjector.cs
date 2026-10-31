using RemoteDesk.Domain;
using RemoteDesk.Security.Consent;

namespace RemoteDesk.Input;

internal sealed class GuardedInputInjector(IConsentGate consentGate) : IInputInjector
{
    public bool TryInject(SessionId sessionId, InputEvent inputEvent)
    {
        ArgumentNullException.ThrowIfNull(inputEvent);
        return consentGate.GetGrantedAccess(sessionId) == SessionAccessLevel.FullControl;
    }
}

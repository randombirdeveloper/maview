using RemoteDesk.Domain;
using RemoteDesk.Security.Consent;

namespace RemoteDesk.Input;

internal sealed class GuardedInputInjector(IConsentGate consentGate) : IInputInjector
{
    private readonly Win32DesktopInputDispatcher _dispatcher = new();

    public bool IsWindowDragActive => _dispatcher.IsWindowDragActive;

    public void AttachExcludedWindow(IntPtr windowHandle) =>
        _dispatcher.AttachExcludedWindow(windowHandle);

    public bool TryInject(SessionId sessionId, InputEvent inputEvent)
    {
        ArgumentNullException.ThrowIfNull(inputEvent);
        if (consentGate.GetGrantedAccess(sessionId) != SessionAccessLevel.FullControl)
        {
            _dispatcher.ResetDragState();
            return false;
        }

        _dispatcher.DispatchIfActive(inputEvent);
        return true;
    }
}

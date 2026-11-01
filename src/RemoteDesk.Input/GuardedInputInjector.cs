using RemoteDesk.Domain;
using RemoteDesk.Security.Consent;

namespace RemoteDesk.Input;

internal sealed class GuardedInputInjector(IConsentGate consentGate) : IInputInjector
{
    private readonly Win32DesktopInputDispatcher _dispatcher = new();
    private readonly SendInputHardwareDispatcher _hardware = new();
    private readonly Win32CursorCapture _cursorCapture = new();

    public bool IsWindowDragActive => _dispatcher.IsWindowDragActive;

    public void AttachExcludedWindow(IntPtr windowHandle)
    {
        _dispatcher.AttachExcludedWindow(windowHandle);
        _hardware.AttachExcludedWindow(windowHandle);
    }

    public RemoteCursorState CaptureCursorState() => _cursorCapture.CaptureCurrentState();

    public bool TryInject(SessionId sessionId, InputEvent inputEvent)
    {
        ArgumentNullException.ThrowIfNull(inputEvent);
        if (consentGate.GetGrantedAccess(sessionId) != SessionAccessLevel.FullControl)
        {
            _dispatcher.ResetDragState();
            return false;
        }

        _dispatcher.DispatchIfActive(inputEvent);
        _hardware.DispatchIfActive(inputEvent);
        return true;
    }

    public bool TryInjectSpecialAction(SessionId sessionId, SpecialKeyAction action)
    {
        if (consentGate.GetGrantedAccess(sessionId) != SessionAccessLevel.FullControl)
        {
            return false;
        }

        _hardware.DispatchSpecialAction(action);
        return true;
    }
}

using RemoteDesk.Domain;

namespace RemoteDesk.Input;

public interface IInputInjector
{
    bool IsWindowDragActive { get; }

    bool TryInject(SessionId sessionId, InputEvent inputEvent);

    bool TryInjectSpecialAction(SessionId sessionId, SpecialKeyAction action);

    RemoteCursorState CaptureCursorState();

    void AttachExcludedWindow(IntPtr windowHandle);
}

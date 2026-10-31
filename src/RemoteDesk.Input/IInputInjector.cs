using RemoteDesk.Domain;

namespace RemoteDesk.Input;

public interface IInputInjector
{
    bool TryInject(SessionId sessionId, InputEvent inputEvent);

    void AttachExcludedWindow(IntPtr windowHandle);
}

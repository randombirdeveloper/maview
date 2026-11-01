namespace RemoteDesk.Input;

internal sealed class SendInputHardwareDispatcher
{
    private const ushort VkControl = 0x11;
    private const ushort VkAlt = 0x12;
    private const ushort VkShift = 0x10;
    private const ushort VkDelete = 0x2E;
    private const ushort VkEscape = 0x1B;
    private const ushort VkWin = 0x5B;
    private const ushort VkD = 0x44;
    private const ushort VkTab = 0x09;
    private IntPtr _excludedHwnd;

    public bool IsEnabled { get; set; } = true;

    public void AttachExcludedWindow(IntPtr hwnd) => _excludedHwnd = hwnd;

    public void DispatchSpecialAction(SpecialKeyAction action)
    {
        if (!IsEnabled || !OperatingSystem.IsWindows())
        {
            return;
        }

        switch (action)
        {
            case SpecialKeyAction.CtrlAltDel:
                SendCtrlAltDel();
                break;
            case SpecialKeyAction.WinD:
                SendKeyCombo(VkWin, VkD);
                break;
            case SpecialKeyAction.WinL:
                SendInputNative.LockWorkStation();
                break;
            case SpecialKeyAction.AltTab:
                SendKeyCombo(VkAlt, VkTab);
                break;
            case SpecialKeyAction.CtrlShiftEsc:
                SendThreeKeyCombo(VkControl, VkShift, VkEscape);
                break;
        }
    }

    public void DispatchIfActive(InputEvent inputEvent)
    {
        if (!IsEnabled || !OperatingSystem.IsWindows() || inputEvent.ActionKind == InputActionKind.KeyOrButton)
        {
            return;
        }

        var screenPt = Win32DesktopInputDispatcher.MapToScreen(
            (inputEvent.X, inputEvent.Y),
            (inputEvent.ViewportWidth, inputEvent.ViewportHeight),
            Win32InputNative.GetScreenDimensions());

        DispatchAction(inputEvent, screenPt);
    }

    private static void DispatchAction(InputEvent inputEvent, (int X, int Y) screenPt)
    {
        switch (inputEvent.ActionKind)
        {
            case InputActionKind.PointerMove:
                SendInputNative.MoveCursor(screenPt.X, screenPt.Y);
                break;
            case InputActionKind.LeftButtonDown:
                SendInputNative.MoveCursor(screenPt.X, screenPt.Y);
                SendInputNative.SendMouse(SendInputNative.MouseEventF_LeftDown);
                break;
            case InputActionKind.LeftButtonDrag:
                SendInputNative.MoveCursor(screenPt.X, screenPt.Y);
                break;
            case InputActionKind.LeftButtonUp:
                SendInputNative.MoveCursor(screenPt.X, screenPt.Y);
                SendInputNative.SendMouse(SendInputNative.MouseEventF_LeftUp);
                break;
            case InputActionKind.RightButtonDown:
                SendInputNative.MoveCursor(screenPt.X, screenPt.Y);
                SendInputNative.SendMouse(SendInputNative.MouseEventF_RightDown);
                break;
            case InputActionKind.RightButtonUp:
                SendInputNative.MoveCursor(screenPt.X, screenPt.Y);
                SendInputNative.SendMouse(SendInputNative.MouseEventF_RightUp);
                break;
            case InputActionKind.LeftDoubleClick:
                DispatchDoubleClick(screenPt);
                break;
            case InputActionKind.MouseWheel:
                SendInputNative.SendMouse(SendInputNative.MouseEventF_Wheel, (uint)inputEvent.WheelDelta);
                break;
            case InputActionKind.KeyDown:
            case InputActionKind.KeyUp:
                DispatchKeyboard(inputEvent);
                break;
        }
    }

    private static void DispatchDoubleClick((int X, int Y) screenPt)
    {
        SendInputNative.MoveCursor(screenPt.X, screenPt.Y);
        SendInputNative.SendMouse(SendInputNative.MouseEventF_LeftDown);
        SendInputNative.SendMouse(SendInputNative.MouseEventF_LeftUp);
        SendInputNative.SendMouse(SendInputNative.MouseEventF_LeftDown);
        SendInputNative.SendMouse(SendInputNative.MouseEventF_LeftUp);
    }

    private static void DispatchKeyboard(InputEvent inputEvent)
    {
        var isDown = inputEvent.ActionKind == InputActionKind.KeyDown;
        var upFlag = isDown ? 0u : SendInputNative.KeyEventF_KeyUp;
        if (inputEvent.CharacterCode > 0)
        {
            SendInputNative.SendKeyboard(0, (ushort)inputEvent.CharacterCode, SendInputNative.KeyEventF_Unicode | upFlag);
            return;
        }

        if (inputEvent.KeyCode > 0)
        {
            SendInputNative.SendKeyboard((ushort)inputEvent.KeyCode, 0, upFlag);
        }
    }

    private static void SendKeyCombo(ushort modVk, ushort keyVk)
    {
        SendInputNative.SendKeyboard(modVk, 0, 0);
        SendInputNative.SendKeyboard(keyVk, 0, 0);
        SendInputNative.SendKeyboard(keyVk, 0, SendInputNative.KeyEventF_KeyUp);
        SendInputNative.SendKeyboard(modVk, 0, SendInputNative.KeyEventF_KeyUp);
    }

    private static void SendThreeKeyCombo(ushort mod1, ushort mod2, ushort key)
    {
        SendInputNative.SendKeyboard(mod1, 0, 0);
        SendInputNative.SendKeyboard(mod2, 0, 0);
        SendInputNative.SendKeyboard(key, 0, 0);
        SendInputNative.SendKeyboard(key, 0, SendInputNative.KeyEventF_KeyUp);
        SendInputNative.SendKeyboard(mod2, 0, SendInputNative.KeyEventF_KeyUp);
        SendInputNative.SendKeyboard(mod1, 0, SendInputNative.KeyEventF_KeyUp);
    }

    private static void SendCtrlAltDel()
    {
        SendInputNative.SendKeyboard(VkControl, 0, 0);
        SendInputNative.SendKeyboard(VkAlt, 0, 0);
        SendInputNative.SendKeyboard(VkDelete, 0, 0);
        SendInputNative.SendKeyboard(VkDelete, 0, SendInputNative.KeyEventF_KeyUp);
        SendInputNative.SendKeyboard(VkAlt, 0, SendInputNative.KeyEventF_KeyUp);
        SendInputNative.SendKeyboard(VkControl, 0, SendInputNative.KeyEventF_KeyUp);
    }
}

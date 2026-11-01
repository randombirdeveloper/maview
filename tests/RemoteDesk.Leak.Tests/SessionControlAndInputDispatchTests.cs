using System.Runtime.InteropServices;
using Avalonia.Input;
using RemoteDesk.Desktop.Controls;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Input;
using Shouldly;
using Xunit;

namespace RemoteDesk.Leak.Tests;

public sealed class SessionControlAndInputDispatchTests
{
    private const int WsChild = 0x40000000;
    private const int WsVisible = 0x10000000;
    private const int EsMultiline = 0x0004;
    private const int EsAutoHScroll = 0x0080;
    private const uint PmRemove = 0x0001;

    [Fact]
    public void AttachExcludedWindow_AndPointerMove_PreservesPrimaryWindowAndActiveControlFocus()
    {
        var dispatcher = new Win32DesktopInputDispatcher();
        var mainHwnd = new IntPtr(1001);
        var widgetHwnd = new IntPtr(2002);
        var editHwnd = new IntPtr(3002);

        dispatcher.AttachExcludedWindow(mainHwnd);
        dispatcher.AttachExcludedWindow(widgetHwnd);
        dispatcher.SelectActiveControl(new IntPtr(3001), editHwnd);
        dispatcher.DispatchIfActive(new InputEvent(50, 50, 0) { ActionKind = InputActionKind.PointerMove });
        dispatcher.DispatchIfActive(new InputEvent(80, 80, 0) { ActionKind = InputActionKind.MouseWheel, WheelDelta = 120 });

        dispatcher.PrimaryExcludedWindow.ShouldBe(mainHwnd);
        dispatcher.ActiveControl.ShouldBe(editHwnd);

        dispatcher.AttachExcludedWindow(IntPtr.Zero);
        dispatcher.PrimaryExcludedWindow.ShouldBe(IntPtr.Zero);
        dispatcher.ActiveControl.ShouldBe(IntPtr.Zero);
    }

    [Fact]
    public void ResolveCharacterCode_AvaloniaKeyMapper_HandlesShiftTurkishKeySymbolAndCtrlShortcuts()
    {
        AvaloniaKeyMapper.ResolveCharacterCode(Key.A, KeyModifiers.None).ShouldBe('a');
        AvaloniaKeyMapper.ResolveCharacterCode(Key.A, KeyModifiers.Shift).ShouldBe('A');
        AvaloniaKeyMapper.ResolveCharacterCode(Key.D1, KeyModifiers.Shift).ShouldBe('!');
        AvaloniaKeyMapper.ResolveCharacterCode(Key.Multiply, KeyModifiers.None).ShouldBe('*');
        AvaloniaKeyMapper.ResolveCharacterCode(Key.OemSemicolon, KeyModifiers.Shift).ShouldBe(0);
        AvaloniaKeyMapper.ResolveCharacterCode(Key.OemOpenBrackets, KeyModifiers.None).ShouldBe(0);
        AvaloniaKeyMapper.ResolveCharacterCode(Key.OemQuotes, KeyModifiers.None, "i").ShouldBe('i');
        AvaloniaKeyMapper.ResolveCharacterCode(Key.OemQuotes, KeyModifiers.Shift, "İ").ShouldBe('İ');
        AvaloniaKeyMapper.ResolveCharacterCode(Key.OemOpenBrackets, KeyModifiers.None, "ğ").ShouldBe('ğ');
        AvaloniaKeyMapper.ResolveCharacterCode(Key.OemSemicolon, KeyModifiers.None, "ş").ShouldBe('ş');
        AvaloniaKeyMapper.ResolveCharacterCode(Key.C, KeyModifiers.Control, "c").ShouldBe(0);
        AvaloniaKeyMapper.ResolveCharacterCode(Key.Q, KeyModifiers.Control | KeyModifiers.Alt, "@").ShouldBe('@');
        VerifyKeyDeferralAndLParamFlags();
    }

    private static void VerifyKeyDeferralAndLParamFlags()
    {
        AvaloniaKeyMapper.ToVirtualKey(Key.OemBackslash).ShouldBe(0xE2);
        AvaloniaKeyMapper.ShouldDeferToTextInput(Key.OemOpenBrackets, KeyModifiers.None).ShouldBeTrue();
        AvaloniaKeyMapper.ShouldDeferToTextInput(Key.Q, KeyModifiers.Control | KeyModifiers.Alt, "@").ShouldBeTrue();
        AvaloniaKeyMapper.ShouldDeferToTextInput(Key.Space, KeyModifiers.None, " ").ShouldBeFalse();
        AvaloniaKeyMapper.ShouldDeferToTextInput(Key.Return, KeyModifiers.None).ShouldBeFalse();
        AvaloniaKeyMapper.ShouldDeferToTextInput(Key.Tab, KeyModifiers.None).ShouldBeFalse();
        AvaloniaKeyMapper.ShouldDeferToTextInput(Key.Back, KeyModifiers.None).ShouldBeFalse();
        AvaloniaKeyMapper.ShouldDeferToTextInput(Key.C, KeyModifiers.Control, "c").ShouldBeFalse();
        AvaloniaKeyMapper.IsTextInputChar(' ').ShouldBeFalse();
        AvaloniaKeyMapper.IsTextInputChar('\r').ShouldBeFalse();
        AvaloniaKeyMapper.IsTextInputChar((char)0x7F).ShouldBeFalse();
        AvaloniaKeyMapper.IsTextInputChar('ğ').ShouldBeTrue();
        AvaloniaKeyMapper.FilterTextInput(" ").ShouldBe(string.Empty);
        AvaloniaKeyMapper.FilterTextInput("\r\t\b").ShouldBe(string.Empty);
        AvaloniaKeyMapper.FilterTextInput("ğ").ShouldBe("ğ");
        AvaloniaKeyMapper.FilterTextInput("merhaba dünya").ShouldBe("merhaba dünya");
        var enterLParam = (int)Win32KeyboardMapper.BuildKeyMessageLParam(0x0D, isDown: true, suppressCharTranslation: true).ToInt64();
        (enterLParam & 0x40000000).ShouldBe(0);
        (enterLParam & unchecked((int)0x80000000)).ShouldNotBe(0);
        ActiveSessionWidgetWindow.CalculateBottomRightPosition((-1920, 0, 1920, 1040), (352, 142), 18).ShouldBe((-370, 880));
    }

    [Fact]
    public void DispatchKeyboardEvent_RealWin32EditControl_TypesShiftedTurkishBackspaceSpaceEnterTabAndAltGrWithoutDuplication()
    {
        if (!OperatingSystem.IsWindows()) { return; }
        var (parentHwnd, editHwnd) = CreateHiddenEditHost();
        try
        {
            editHwnd.ShouldNotBe(IntPtr.Zero);
            SendTypingSequence(editHwnd);
            var queuedKeyDowns = PumpAndCountKeyDowns();
            var text = ReadEditControlText(editHwnd);

            queuedKeyDowns.ShouldContain(0x20);
            queuedKeyDowns.ShouldContain(0x09);
            queuedKeyDowns.ShouldContain(0x0D);
            text.ShouldBe("Meİğüşöç! \t@\r\nOk");
        }
        finally
        {
            if (parentHwnd != IntPtr.Zero) { _ = DestroyWindow(parentHwnd); }
        }
    }

    [Fact]
    public void Win32InputNative_ShellProtectionNonClientDoubleClickActivationAndScreenDimensions_WorkConsistently()
    {
        if (!OperatingSystem.IsWindows()) { return; }
        RemoteDesk.Capture.Win32ScreenCaptureNative.GetScreenDimensions().ShouldBe(Win32InputNative.GetScreenDimensions());
        Win32InputNative.IsShellClassName("Progman").ShouldBeTrue();
        Win32InputNative.IsShellClassName("WorkerW").ShouldBeTrue();
        Win32InputNative.IsShellClassName("Shell_TrayWnd").ShouldBeTrue();
        Win32InputNative.IsShellClassName("Notepad").ShouldBeFalse();
        Win32InputNative.IsDesktopOrShellWindow(GetDesktopWindow()).ShouldBeTrue();
        Win32InputNative.IsEmptyWorkerWindow(IntPtr.Zero).ShouldBeFalse();
        Win32InputNative.IsEmptyWorkerWindow(GetDesktopWindow()).ShouldBeFalse();
        Win32InputNative.IsEmptyWorkerWindow("WorkerW", IntPtr.Zero).ShouldBeTrue();
        Win32InputNative.IsEmptyWorkerWindow("WorkerW", new IntPtr(1)).ShouldBeFalse();
        Win32InputNative.IsEmptyWorkerWindow("Progman", IntPtr.Zero).ShouldBeFalse();
        Win32InputNative.IsEmptyWorkerWindow(Win32InputNative.FindTopWindowBehind(new IntPtr(1001), (10, 10))).ShouldBeFalse();
        Win32InputNative.TryGetWindowOrigin(GetDesktopWindow(), out _).ShouldBeFalse();
        Win32InputNative.TryDispatchWindowCommand(GetDesktopWindow(), Win32InputNative.HtClose).ShouldBeFalse();
        Win32InputNative.IsNonClientInteractiveHit(Win32InputNative.HtVScroll).ShouldBeTrue();
        Win32InputNative.IsNonClientInteractiveHit(Win32InputNative.HtMenu).ShouldBeTrue();
        Win32InputNative.IsNonClientInteractiveHit(Win32InputNative.HtClient).ShouldBeFalse();
        VerifyMouseActivationNonClientAndDoubleClickMessages();
    }

    private static void VerifyMouseActivationNonClientAndDoubleClickMessages()
    {
        var (parentHwnd, editHwnd) = CreateHiddenEditHost();
        try
        {
            var dispatcher = new Win32DesktopInputDispatcher();
            Win32InputNative.HasDoubleClickClassStyle(editHwnd).ShouldBeTrue();
            dispatcher.SelectActiveControl(parentHwnd, editHwnd, forceActivate: true);
            _ = DrainPostedMessages();
            dispatcher.SelectActiveControl(parentHwnd, editHwnd, forceActivate: true);
            Win32InputNative.PostNonClientMouseMessage(editHwnd, (120, 80), (Win32InputNative.WmNcLButtonDown, Win32InputNative.HtVScroll));
            Win32InputNative.PostNonClientMouseMessage(editHwnd, (120, 80), (Win32InputNative.WmNcLButtonUp, Win32InputNative.HtVScroll));
            Win32InputNative.PostClientDoubleClick(editHwnd, (20, 20));
            var messages = DrainPostedMessages();

            messages.ShouldContain(Win32InputNative.WmMouseActivate);
            messages.ShouldContain(Win32InputNative.WmSetCursor);
            messages.ShouldContain(Win32InputNative.WmNcLButtonDown);
            messages.ShouldContain(Win32InputNative.WmNcLButtonUp);
            messages.ShouldContain(Win32InputNative.WmLButtonDblClk);
        }
        finally
        {
            if (parentHwnd != IntPtr.Zero) { _ = DestroyWindow(parentHwnd); }
        }
    }

    private static void SendTypingSequence(IntPtr editHwnd)
    {
        var dispatcher = new Win32DesktopInputDispatcher();
        dispatcher.AttachExcludedWindow(new IntPtr(1001));
        dispatcher.SelectActiveControl(IntPtr.Zero, editHwnd);
        _ = DrainPostedMessages();
        dispatcher.DispatchIfActive(new InputEvent(0, 0, 0x4D) { ActionKind = InputActionKind.KeyDown, IsShiftDown = true });
        dispatcher.DispatchIfActive(new InputEvent(0, 0, 0x45) { ActionKind = InputActionKind.KeyDown });
        dispatcher.DispatchIfActive(new InputEvent(0, 0, 0x58) { ActionKind = InputActionKind.KeyDown });
        dispatcher.DispatchIfActive(new InputEvent(0, 0, 0x08) { ActionKind = InputActionKind.KeyDown });
        dispatcher.DispatchIfActive(new InputEvent(0, 0, 0x08) { ActionKind = InputActionKind.KeyUp });
        foreach (var ch in "İğüşöç")
        {
            dispatcher.DispatchIfActive(new InputEvent(0, 0, 0) { ActionKind = InputActionKind.KeyDown, CharacterCode = ch });
        }

        dispatcher.DispatchIfActive(new InputEvent(0, 0, 0x31) { ActionKind = InputActionKind.KeyDown, IsShiftDown = true });
        AppendSpaceTabAltGrEnterAndSuffix(dispatcher);
    }

    private static void AppendSpaceTabAltGrEnterAndSuffix(Win32DesktopInputDispatcher dispatcher)
    {
        dispatcher.DispatchIfActive(new InputEvent(0, 0, 0x20) { ActionKind = InputActionKind.KeyDown });
        dispatcher.DispatchIfActive(new InputEvent(0, 0, 0x20) { ActionKind = InputActionKind.KeyUp });
        dispatcher.DispatchIfActive(new InputEvent(0, 0, 0x09) { ActionKind = InputActionKind.KeyDown });
        dispatcher.DispatchIfActive(new InputEvent(0, 0, 0x09) { ActionKind = InputActionKind.KeyUp });
        dispatcher.DispatchIfActive(new InputEvent(0, 0, 0x11) { ActionKind = InputActionKind.KeyDown });
        dispatcher.DispatchIfActive(new InputEvent(0, 0, 0x12) { ActionKind = InputActionKind.KeyDown });
        dispatcher.DispatchIfActive(new InputEvent(0, 0, 0) { ActionKind = InputActionKind.KeyDown, CharacterCode = '@' });
        dispatcher.DispatchIfActive(new InputEvent(0, 0, 0x0D) { ActionKind = InputActionKind.KeyDown });
        dispatcher.DispatchIfActive(new InputEvent(0, 0, 0x0D) { ActionKind = InputActionKind.KeyUp });
        dispatcher.DispatchIfActive(new InputEvent(0, 0, 0x4F) { ActionKind = InputActionKind.KeyDown, IsShiftDown = true });
        dispatcher.DispatchIfActive(new InputEvent(0, 0, 0x4B) { ActionKind = InputActionKind.KeyDown });
        dispatcher.DispatchIfActive(new InputEvent(0, 0, 0x43) { ActionKind = InputActionKind.KeyDown, IsControlDown = true });
    }

    private static (IntPtr Parent, IntPtr Edit) CreateHiddenEditHost()
    {
        var parent = CreateWindowExW(0, "STATIC", string.Empty, 0, 0, 0, 320, 120, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        var style = WsChild | WsVisible | EsMultiline | EsAutoHScroll;
        var edit = CreateWindowExW(0, "EDIT", string.Empty, style, 0, 0, 300, 100, parent, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        return (parent, edit);
    }

    private static List<int> PumpAndCountKeyDowns()
    {
        var keyDowns = new List<int>();
        while (PeekMessageW(out var msg, IntPtr.Zero, 0, 0, PmRemove))
        {
            if (msg.Message == Win32InputNative.WmKeyDown) { keyDowns.Add((int)msg.WParam.ToInt64()); }
            _ = TranslateMessage(ref msg);
            _ = DispatchMessageW(ref msg);
        }

        return keyDowns;
    }

    private static List<uint> DrainPostedMessages()
    {
        var messages = new List<uint>();
        while (PeekMessageW(out var msg, IntPtr.Zero, 0, 0, PmRemove))
        {
            messages.Add(msg.Message);
        }

        return messages;
    }

    private static string ReadEditControlText(IntPtr hwnd)
    {
        var buffer = new char[128];
        var len = GetWindowTextW(hwnd, buffer, buffer.Length);
        return len > 0 ? new string(buffer, 0, len) : string.Empty;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeMsg
    {
        public IntPtr Hwnd;
        public uint Message;
        public IntPtr WParam;
        public IntPtr LParam;
        public uint Time;
        public int PtX;
        public int PtY;
    }

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true)]
    private static extern IntPtr GetDesktopWindow();

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateWindowExW(int exStyle, string className, string windowName, int style, int x, int y, int width, int height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyWindow(IntPtr hWnd);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PeekMessageW(out NativeMsg lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax, uint wRemoveMsg);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool TranslateMessage(ref NativeMsg lpMsg);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true)]
    private static extern IntPtr DispatchMessageW(ref NativeMsg lpMsg);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextW(IntPtr hWnd, [Out] char[] lpString, int nMaxCount);
}

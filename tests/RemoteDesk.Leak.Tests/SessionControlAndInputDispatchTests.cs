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
        AvaloniaKeyMapper.ResolveCharacterCode(Key.OemSemicolon, KeyModifiers.Shift).ShouldBe(':');
        AvaloniaKeyMapper.ResolveCharacterCode(Key.OemQuotes, KeyModifiers.None, "i").ShouldBe('i');
        AvaloniaKeyMapper.ResolveCharacterCode(Key.OemQuotes, KeyModifiers.Shift, "İ").ShouldBe('İ');
        AvaloniaKeyMapper.ResolveCharacterCode(Key.OemOpenBrackets, KeyModifiers.None, "ğ").ShouldBe('ğ');
        AvaloniaKeyMapper.ResolveCharacterCode(Key.OemSemicolon, KeyModifiers.None, "ş").ShouldBe('ş');
        AvaloniaKeyMapper.ResolveCharacterCode(Key.C, KeyModifiers.Control, "c").ShouldBe(0);
        AvaloniaKeyMapper.ResolveCharacterCode(Key.Q, KeyModifiers.Control | KeyModifiers.Alt, "@").ShouldBe('@');
        ActiveSessionWidgetWindow.CalculateBottomRightPosition((-1920, 0, 1920, 1040), (352, 142), 18).ShouldBe((-370, 880));
    }

    [Fact]
    public void DispatchKeyboardEvent_RealWin32EditControl_TypesShiftedTurkishBackspaceAndCtrlWithoutDuplication()
    {
        if (!OperatingSystem.IsWindows()) { return; }
        var (parentHwnd, editHwnd) = CreateHiddenEditHost();
        try
        {
            editHwnd.ShouldNotBe(IntPtr.Zero);
            SendTypingSequence(editHwnd);
            PumpPendingMessages();
            var text = ReadEditControlText(editHwnd);
            text.ShouldBe("Meİğüşöç!");
        }
        finally
        {
            if (parentHwnd != IntPtr.Zero) { _ = DestroyWindow(parentHwnd); }
        }
    }

    private static void SendTypingSequence(IntPtr editHwnd)
    {
        Win32InputNative.DispatchKeyboardEvent(editHwnd, new InputEvent(0, 0, 0x4D) { ActionKind = InputActionKind.KeyDown }, (true, false));
        Win32InputNative.DispatchKeyboardEvent(editHwnd, new InputEvent(0, 0, 0x45) { ActionKind = InputActionKind.KeyDown }, (false, false));
        Win32InputNative.DispatchKeyboardEvent(editHwnd, new InputEvent(0, 0, 0x58) { ActionKind = InputActionKind.KeyDown }, (false, false));
        Win32InputNative.DispatchKeyboardEvent(editHwnd, new InputEvent(0, 0, 0x08) { ActionKind = InputActionKind.KeyDown }, (false, false));
        Win32InputNative.DispatchKeyboardEvent(editHwnd, new InputEvent(0, 0, 0x08) { ActionKind = InputActionKind.KeyUp }, (false, false));
        foreach (var ch in "İğüşöç")
        {
            Win32InputNative.DispatchKeyboardEvent(editHwnd, new InputEvent(0, 0, 0) { ActionKind = InputActionKind.KeyDown, CharacterCode = ch }, (false, false));
        }

        Win32InputNative.DispatchKeyboardEvent(editHwnd, new InputEvent(0, 0, 0x31) { ActionKind = InputActionKind.KeyDown }, (true, false));
        Win32InputNative.DispatchKeyboardEvent(editHwnd, new InputEvent(0, 0, 0x43) { ActionKind = InputActionKind.KeyDown }, (false, true));
    }

    private static (IntPtr Parent, IntPtr Edit) CreateHiddenEditHost()
    {
        var parent = CreateWindowExW(0, "STATIC", string.Empty, 0, 0, 0, 320, 120, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        var style = WsChild | WsVisible | EsMultiline | EsAutoHScroll;
        var edit = CreateWindowExW(0, "EDIT", string.Empty, style, 0, 0, 300, 100, parent, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        return (parent, edit);
    }

    private static void PumpPendingMessages()
    {
        while (PeekMessageW(out var msg, IntPtr.Zero, 0, 0, PmRemove))
        {
            _ = TranslateMessage(ref msg);
            _ = DispatchMessageW(ref msg);
        }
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

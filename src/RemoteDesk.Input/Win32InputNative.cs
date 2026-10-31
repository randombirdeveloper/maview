using System.Runtime.InteropServices;

namespace RemoteDesk.Input;

internal static class Win32InputNative
{
    public const uint WmMouseMove = 0x0200;
    public const uint WmLButtonDown = 0x0201;
    public const uint WmLButtonUp = 0x0202;
    public const uint WmLButtonDblClk = 0x0203;
    public const uint WmRButtonDown = 0x0204;
    public const uint WmRButtonUp = 0x0205;
    public const uint WmMouseWheel = 0x020A;
    public const uint WmKeyDown = 0x0100;
    public const uint WmKeyUp = 0x0101;
    public const uint WmChar = 0x0102;
    public const int HtCaption = 2;
    public const int HtMinButton = 8;
    public const int HtMaxButton = 9;
    public const int HtClose = 20;
    public static readonly IntPtr MkLButton = new(1);
    public static readonly IntPtr MkRButton = new(2);
    private const uint WmActivate = 0x0006;
    private const uint WmSetFocus = 0x0007;
    private const uint WmNcHitTest = 0x0084;
    private const uint WmSysCommand = 0x0112;
    private const int WaClickActive = 2;
    private const int ScMinimize = 0xF020;
    private const int ScMaximize = 0xF030;
    private const int ScRestore = 0xF120;
    private const int ScClose = 0xF060;
    private const int GwlExStyle = -20;
    private const int WsExTransparent = 0x00000020;
    private const uint GwHwndNext = 2;
    private const uint CwpSkipAll = 0x0007;
    private const uint SwpMoveOnly = 0x0001 | 0x0004 | 0x0010 | 0x4000;
    private const uint SwpPromoteBehind = 0x0001 | 0x0002 | 0x0010 | 0x4000;
    private const uint SmtoAbortIfHung = 0x0002;
    private const int DwmwaCloaked = 14;

    public static (int Width, int Height) GetScreenDimensions() =>
        (Math.Max(1, GetSystemMetrics(0)), Math.Max(1, GetSystemMetrics(1)));

    public static IntPtr FindTopWindowBehind(IntPtr excludedHwnd, (int X, int Y) screenPt)
    {
        var currentPid = (uint)Environment.ProcessId;
        for (var hwnd = GetTopWindow(IntPtr.Zero); hwnd != IntPtr.Zero; hwnd = GetWindow(hwnd, GwHwndNext))
        {
            if (IsCandidateWindowAtPoint(hwnd, (excludedHwnd, currentPid), screenPt)) { return hwnd; }
        }

        return IntPtr.Zero;
    }

    public static IntPtr ResolveChildControl(IntPtr rootHwnd, (int X, int Y) screenPt)
    {
        if (rootHwnd == IntPtr.Zero) { return IntPtr.Zero; }
        var current = rootHwnd;
        for (var depth = 0; depth < 12; depth++)
        {
            var pt = new NativePoint(screenPt.X, screenPt.Y);
            if (!ScreenToClient(current, ref pt)) { break; }
            var child = ChildWindowFromPointEx(current, pt, CwpSkipAll);
            if (child == IntPtr.Zero || child == current) { break; }
            current = child;
        }

        return current;
    }

    public static IntPtr ResolveTargetControl(IntPtr excludedHwnd, (int X, int Y) screenPt) =>
        ResolveChildControl(FindTopWindowBehind(excludedHwnd, screenPt), screenPt);

    public static int HitTestWindow(IntPtr rootHwnd, (int X, int Y) screenPt)
    {
        if (rootHwnd == IntPtr.Zero) { return 0; }
        var ok = SendMessageTimeoutW(rootHwnd, WmNcHitTest, IntPtr.Zero, MakeLParam(screenPt.X, screenPt.Y), SmtoAbortIfHung, 35, out var hit);
        return ok == IntPtr.Zero ? 0 : (int)hit.ToInt64();
    }

    public static bool TryGetWindowOrigin(IntPtr rootHwnd, out (int Left, int Top) windowOrigin)
    {
        windowOrigin = (0, 0);
        if (rootHwnd == IntPtr.Zero || IsZoomed(rootHwnd) || !GetWindowRect(rootHwnd, out var rect)) { return false; }
        windowOrigin = (rect.Left, rect.Top);
        return true;
    }

    public static void PromoteWindowBehindExcluded(IntPtr rootHwnd, IntPtr excludedHwnd)
    {
        if (rootHwnd != IntPtr.Zero && excludedHwnd != IntPtr.Zero && rootHwnd != excludedHwnd)
        {
            _ = SetWindowPos(rootHwnd, excludedHwnd, 0, 0, 0, 0, SwpPromoteBehind);
        }
    }

    public static void ActivateTargetControl(IntPtr rootHwnd, IntPtr targetHwnd)
    {
        if (rootHwnd != IntPtr.Zero) { _ = PostMessageW(rootHwnd, WmActivate, new IntPtr(WaClickActive), IntPtr.Zero); }
        if (targetHwnd != IntPtr.Zero) { _ = PostMessageW(targetHwnd, WmSetFocus, IntPtr.Zero, IntPtr.Zero); }
    }

    public static bool TryDispatchWindowCommand(IntPtr rootHwnd, int hitCode)
    {
        if (rootHwnd == IntPtr.Zero) { return false; }
        var sysCmd = hitCode switch
        {
            HtMinButton => ScMinimize,
            HtMaxButton => IsZoomed(rootHwnd) ? ScRestore : ScMaximize,
            HtClose => ScClose,
            _ => 0
        };
        if (sysCmd == 0) { return false; }
        _ = PostMessageW(rootHwnd, WmSysCommand, new IntPtr(sysCmd), IntPtr.Zero);
        return true;
    }

    public static void ToggleWindowMaximize(IntPtr rootHwnd)
    {
        if (rootHwnd != IntPtr.Zero)
        {
            _ = PostMessageW(rootHwnd, WmSysCommand, new IntPtr(IsZoomed(rootHwnd) ? ScRestore : ScMaximize), IntPtr.Zero);
        }
    }

    public static void MoveWindowAsync(IntPtr hwnd, int left, int top)
    {
        if (hwnd != IntPtr.Zero) { _ = SetWindowPos(hwnd, IntPtr.Zero, left, top, 0, 0, SwpMoveOnly); }
    }

    public static void PostClientMouseMessage(IntPtr targetHwnd, (int X, int Y) screenPt, (uint Msg, IntPtr WParam) packet)
    {
        var pt = new NativePoint(screenPt.X, screenPt.Y);
        if (targetHwnd != IntPtr.Zero && ScreenToClient(targetHwnd, ref pt))
        {
            _ = PostMessageW(targetHwnd, packet.Msg, packet.WParam, MakeLParam(pt.X, pt.Y));
        }
    }

    public static void PostWheelMessage(IntPtr targetHwnd, (int X, int Y) screenPt, int wheelDelta)
    {
        if (targetHwnd != IntPtr.Zero)
        {
            var wParam = new IntPtr((short)Math.Clamp(wheelDelta, short.MinValue, short.MaxValue) << 16);
            _ = PostMessageW(targetHwnd, WmMouseWheel, wParam, MakeLParam(screenPt.X, screenPt.Y));
        }
    }

    public static void PostKeyMessage(IntPtr targetHwnd, int keyCode, bool isDown) =>
        DispatchKeyboardEvent(targetHwnd, new InputEvent(0, 0, keyCode) { ActionKind = isDown ? InputActionKind.KeyDown : InputActionKind.KeyUp }, (false, false));

    public static void DispatchKeyboardEvent(IntPtr targetHwnd, InputEvent inputEvent, (bool Shift, bool Ctrl) modifiers)
    {
        if (targetHwnd == IntPtr.Zero) { return; }
        var isDown = inputEvent.ActionKind == InputActionKind.KeyDown;
        if (modifiers.Ctrl) { DispatchCtrlCombination(targetHwnd, inputEvent.KeyCode, isDown); return; }
        var charCode = ResolveEventCharCode(inputEvent, modifiers.Shift);
        if (charCode > 0)
        {
            if (isDown) { _ = PostMessageW(targetHwnd, WmChar, new IntPtr(charCode), new IntPtr(1)); }
            return;
        }

        if (inputEvent.KeyCode > 0)
        {
            var lParam = new IntPtr(isDown ? 1 : unchecked((int)0xC0000001));
            _ = PostMessageW(targetHwnd, isDown ? WmKeyDown : WmKeyUp, new IntPtr(inputEvent.KeyCode), lParam);
        }
    }

    public static bool TryMapVirtualKeyToChar(int vkCode, out int charCode) =>
        Win32KeyboardMapper.TryMapVirtualKeyToChar(vkCode, shiftPressed: false, out charCode);

    public static bool TryMapVirtualKeyToChar(int vkCode, bool shiftPressed, out int charCode) =>
        Win32KeyboardMapper.TryMapVirtualKeyToChar(vkCode, shiftPressed, out charCode);

    private static int ResolveEventCharCode(InputEvent inputEvent, bool shiftPressed) =>
        inputEvent.CharacterCode > 0
            ? inputEvent.CharacterCode
            : (Win32KeyboardMapper.TryMapVirtualKeyToChar(inputEvent.KeyCode, shiftPressed, out var mapped) ? mapped : 0);

    private static void DispatchCtrlCombination(IntPtr targetHwnd, int keyCode, bool isDown)
    {
        if (isDown && Win32KeyboardMapper.TryResolveCtrlCommand(keyCode, out var cmd))
        {
            _ = PostMessageW(targetHwnd, cmd.Msg, cmd.WParam, cmd.LParam);
            return;
        }

        if (keyCode > 0) { _ = PostMessageW(targetHwnd, isDown ? WmKeyDown : WmKeyUp, new IntPtr(keyCode), IntPtr.Zero); }
    }

    private static bool IsCandidateWindowAtPoint(IntPtr hwnd, (IntPtr ExcludedHwnd, uint ExcludedPid) filter, (int X, int Y) screenPt)
    {
        if (hwnd == filter.ExcludedHwnd || !IsEligibleWindowState(hwnd)) { return false; }
        _ = GetWindowThreadProcessId(hwnd, out var pid);
        if (pid == filter.ExcludedPid || !GetWindowRect(hwnd, out var rect)) { return false; }
        return screenPt.X >= rect.Left && screenPt.X < rect.Right && screenPt.Y >= rect.Top && screenPt.Y < rect.Bottom;
    }

    private static bool IsEligibleWindowState(IntPtr hwnd) =>
        IsWindowVisible(hwnd) && IsWindowEnabled(hwnd) && !IsIconic(hwnd) &&
        !IsWindowCloaked(hwnd) && (GetWindowLongW(hwnd, GwlExStyle) & WsExTransparent) == 0;

    private static bool IsWindowCloaked(IntPtr hwnd) =>
        DwmGetWindowAttribute(hwnd, DwmwaCloaked, out var cloaked, sizeof(int)) == 0 && cloaked != 0;

    private static IntPtr MakeLParam(int low, int high) =>
        new((ushort)(low & 0xFFFF) | ((high & 0xFFFF) << 16));

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint(int x, int y)
    {
        public int X = x;
        public int Y = y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true)]
    private static extern int GetSystemMetrics(int nIndex);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true)]
    private static extern IntPtr GetTopWindow(IntPtr hWnd);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true)]
    private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true)]
    private static extern int GetWindowLongW(IntPtr hWnd, int nIndex);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowEnabled(IntPtr hWnd);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(IntPtr hWnd);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsZoomed(IntPtr hWnd);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true)]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr hWnd, out NativeRect lpRect);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ScreenToClient(IntPtr hWnd, ref NativePoint lpPoint);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true)]
    private static extern IntPtr ChildWindowFromPointEx(IntPtr hwndParent, NativePoint pt, uint uFlags);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true)]
    private static extern IntPtr SendMessageTimeoutW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam, uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostMessageW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);
}

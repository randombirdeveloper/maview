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
    public static readonly IntPtr MkLButton = new(1);
    public static readonly IntPtr MkRButton = new(2);
    private const uint WmNcHitTest = 0x0084;
    private const int HtCaption = 2;
    private const uint GwHwndNext = 2;
    private const uint CwpSkipAll = 0x0007;
    private const uint SwpMoveOnly = 0x0001 | 0x0004 | 0x0010 | 0x4000;
    private const uint SmtoAbortIfHung = 0x0002;
    private const int DwmwaCloaked = 14;

    public static (int Width, int Height) GetScreenDimensions() =>
        (Math.Max(1, GetSystemMetrics(0)), Math.Max(1, GetSystemMetrics(1)));

    public static IntPtr FindTopWindowBehind(IntPtr excludedHwnd, (int X, int Y) screenPt)
    {
        var currentPid = (uint)Environment.ProcessId;
        var rect = new int[4];
        for (var hwnd = GetTopWindow(IntPtr.Zero); hwnd != IntPtr.Zero; hwnd = GetWindow(hwnd, GwHwndNext))
        {
            if (IsCandidateWindowAtPoint(hwnd, (excludedHwnd, currentPid), (screenPt, rect)))
            {
                return hwnd;
            }
        }

        return IntPtr.Zero;
    }

    public static IntPtr ResolveChildControl(IntPtr rootHwnd, (int X, int Y) screenPt)
    {
        if (rootHwnd == IntPtr.Zero)
        {
            return IntPtr.Zero;
        }

        var current = rootHwnd;
        var pt = new[] { screenPt.X, screenPt.Y };
        for (var depth = 0; depth < 12; depth++)
        {
            pt[0] = screenPt.X;
            pt[1] = screenPt.Y;
            if (!ScreenToClient(current, pt))
            {
                break;
            }

            var child = ChildWindowFromPointEx(current, pt[0], pt[1], CwpSkipAll);
            if (child == IntPtr.Zero || child == current)
            {
                break;
            }

            current = child;
        }

        return current;
    }

    public static IntPtr ResolveTargetControl(IntPtr excludedHwnd, (int X, int Y) screenPt) =>
        ResolveChildControl(FindTopWindowBehind(excludedHwnd, screenPt), screenPt);

    public static bool TryStartTitleBarDrag(
        IntPtr rootHwnd,
        (int X, int Y) screenPt,
        out (int Left, int Top) windowOrigin)
    {
        windowOrigin = (0, 0);
        if (rootHwnd == IntPtr.Zero || IsZoomed(rootHwnd))
        {
            return false;
        }

        var lParam = MakeLParam(screenPt.X, screenPt.Y);
        var ok = SendMessageTimeoutW(rootHwnd, WmNcHitTest, IntPtr.Zero, lParam, SmtoAbortIfHung, 35, out var hit);
        var rect = new int[4];
        if (ok == IntPtr.Zero || hit.ToInt32() != HtCaption || !GetWindowRect(rootHwnd, rect))
        {
            return false;
        }

        windowOrigin = (rect[0], rect[1]);
        return true;
    }

    public static void MoveWindowAsync(IntPtr hwnd, int left, int top)
    {
        if (hwnd != IntPtr.Zero)
        {
            _ = SetWindowPos(hwnd, IntPtr.Zero, left, top, 0, 0, SwpMoveOnly);
        }
    }

    public static void PostClientMouseMessage(
        IntPtr targetHwnd,
        (int X, int Y) screenPt,
        (uint Msg, IntPtr WParam) packet)
    {
        if (targetHwnd == IntPtr.Zero)
        {
            return;
        }

        var pt = new[] { screenPt.X, screenPt.Y };
        if (ScreenToClient(targetHwnd, pt))
        {
            _ = PostMessageW(targetHwnd, packet.Msg, packet.WParam, MakeLParam(pt[0], pt[1]));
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

    public static void PostKeyMessage(IntPtr targetHwnd, int keyCode, bool isDown)
    {
        if (targetHwnd != IntPtr.Zero && keyCode > 0)
        {
            _ = PostMessageW(targetHwnd, isDown ? WmKeyDown : WmKeyUp, new IntPtr(keyCode), IntPtr.Zero);
        }
    }

    private static bool IsCandidateWindowAtPoint(
        IntPtr hwnd,
        (IntPtr ExcludedHwnd, uint ExcludedPid) filter,
        ((int X, int Y) ScreenPt, int[] RectBuf) hit)
    {
        if (hwnd == filter.ExcludedHwnd || !IsWindowVisible(hwnd) || IsIconic(hwnd) || IsWindowCloaked(hwnd))
        {
            return false;
        }

        _ = GetWindowThreadProcessId(hwnd, out var pid);
        if (pid == filter.ExcludedPid || !GetWindowRect(hwnd, hit.RectBuf))
        {
            return false;
        }

        return hit.ScreenPt.X >= hit.RectBuf[0] && hit.ScreenPt.X < hit.RectBuf[2] &&
               hit.ScreenPt.Y >= hit.RectBuf[1] && hit.ScreenPt.Y < hit.RectBuf[3];
    }

    private static bool IsWindowCloaked(IntPtr hwnd) =>
        DwmGetWindowAttribute(hwnd, DwmwaCloaked, out var cloaked, sizeof(int)) == 0 && cloaked != 0;

    private static IntPtr MakeLParam(int low, int high) =>
        new((ushort)(low & 0xFFFF) | ((high & 0xFFFF) << 16));

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern int GetSystemMetrics(int nIndex);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern IntPtr GetTopWindow(IntPtr hWnd);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(IntPtr hWnd);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsZoomed(IntPtr hWnd);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr hWnd, [Out] int[] lpRect);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ScreenToClient(IntPtr hWnd, [In, Out] int[] lpPoint);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern IntPtr ChildWindowFromPointEx(IntPtr hwndParent, int ptX, int ptY, uint uFlags);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern IntPtr SendMessageTimeoutW(
        IntPtr hWnd,
        uint msg,
        IntPtr wParam,
        IntPtr lParam,
        uint fuFlags,
        uint uTimeout,
        out IntPtr lpdwResult);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostMessageW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);
}

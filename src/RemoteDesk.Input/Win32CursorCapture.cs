using System.Runtime.InteropServices;

namespace RemoteDesk.Input;

internal sealed class Win32CursorCapture
{
    private const int CursorShowing = 0x00000001;
    private const int IdcArrow = 32512;
    private const int IdcIBeam = 32513;
    private const int IdcWait = 32514;
    private const int IdcCross = 32515;
    private const int IdcSizeAll = 32646;
    private const int IdcSizeNs = 32645;
    private const int IdcSizeWe = 32644;
    private const int IdcSizeNwSe = 32642;
    private const int IdcSizeNeSw = 32643;
    private const int IdcNo = 32648;
    private const int IdcHand = 32649;
    private const int IdcHelp = 32651;

    private readonly Dictionary<IntPtr, CursorShapeKind> _knownHandles = [];
    private bool _initialized;

    public RemoteCursorState CaptureCurrentState()
    {
        if (!OperatingSystem.IsWindows())
        {
            return RemoteCursorState.DefaultArrow(0, 0);
        }

        EnsureSystemHandles();
        var info = new CursorInfo { CbSize = Marshal.SizeOf<CursorInfo>() };
        if (!GetCursorInfo(ref info) || (info.Flags & CursorShowing) == 0 || info.HCursor == IntPtr.Zero)
        {
            return RemoteCursorState.Hidden;
        }

        var shape = ResolveShape(info.HCursor, out var hotspotX, out var hotspotY);
        return new RemoteCursorState(true, info.PtScreenPos.X, info.PtScreenPos.Y, hotspotX, hotspotY, shape);
    }

    private void EnsureSystemHandles()
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        RegisterSystemCursor(IdcArrow, CursorShapeKind.Arrow);
        RegisterSystemCursor(IdcIBeam, CursorShapeKind.IBeam);
        RegisterSystemCursor(IdcWait, CursorShapeKind.Wait);
        RegisterSystemCursor(IdcCross, CursorShapeKind.Crosshair);
        RegisterSystemCursor(IdcSizeAll, CursorShapeKind.SizeAll);
        RegisterSystemCursor(IdcSizeNs, CursorShapeKind.SizeNorthSouth);
        RegisterSystemCursor(IdcSizeWe, CursorShapeKind.SizeWestEast);
        RegisterSystemCursor(IdcSizeNwSe, CursorShapeKind.SizeNorthWestSouthEast);
        RegisterSystemCursor(IdcSizeNeSw, CursorShapeKind.SizeNorthEastSouthWest);
        RegisterSystemCursor(IdcNo, CursorShapeKind.NotAllowed);
        RegisterSystemCursor(IdcHand, CursorShapeKind.Hand);
        RegisterSystemCursor(IdcHelp, CursorShapeKind.Help);
    }

    private void RegisterSystemCursor(int cursorId, CursorShapeKind kind)
    {
        var handle = LoadCursor(IntPtr.Zero, (IntPtr)cursorId);
        if (handle != IntPtr.Zero)
        {
            _knownHandles[handle] = kind;
        }
    }

    private CursorShapeKind ResolveShape(IntPtr hCursor, out int hotspotX, out int hotspotY)
    {
        if (_knownHandles.TryGetValue(hCursor, out var standardShape))
        {
            (hotspotX, hotspotY) = GetDefaultHotspot(standardShape);
            return standardShape;
        }

        return ExtractFromIconInfo(hCursor, out hotspotX, out hotspotY);
    }

    private static (int X, int Y) GetDefaultHotspot(CursorShapeKind shape) => shape switch
    {
        CursorShapeKind.IBeam => (4, 10),
        CursorShapeKind.Crosshair => (9, 9),
        CursorShapeKind.Hand => (6, 1),
        CursorShapeKind.SizeAll => (10, 10),
        CursorShapeKind.SizeNorthSouth => (5, 10),
        CursorShapeKind.SizeWestEast => (10, 5),
        _ => (0, 0)
    };

    private static CursorShapeKind ExtractFromIconInfo(IntPtr hCursor, out int hotspotX, out int hotspotY)
    {
        (hotspotX, hotspotY) = (0, 0);
        if (!GetIconInfo(hCursor, out var iconInfo))
        {
            return CursorShapeKind.Arrow;
        }

        try
        {
            hotspotX = iconInfo.XHotspot;
            hotspotY = iconInfo.YHotspot;
            return ClassifyCustomHotspot(hotspotX, hotspotY);
        }
        finally
        {
            CleanupIconBitmaps(iconInfo);
        }
    }

    private static CursorShapeKind ClassifyCustomHotspot(int x, int y)
    {
        if (x > 3 && y > 6)
        {
            return CursorShapeKind.IBeam;
        }

        if (x > 2 && y <= 2)
        {
            return CursorShapeKind.Hand;
        }

        return CursorShapeKind.Arrow;
    }

    private static void CleanupIconBitmaps(IconInfo info)
    {
        if (info.HbmMask != IntPtr.Zero)
        {
            _ = DeleteObject(info.HbmMask);
        }

        if (info.HbmColor != IntPtr.Zero)
        {
            _ = DeleteObject(info.HbmColor);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CursorInfo
    {
        public int CbSize;
        public int Flags;
        public IntPtr HCursor;
        public Point PtScreenPos;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IconInfo
    {
        [MarshalAs(UnmanagedType.Bool)]
        public bool FIcon;
        public int XHotspot;
        public int YHotspot;
        public IntPtr HbmMask;
        public IntPtr HbmColor;
    }

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorInfo(ref CursorInfo pci);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll", EntryPoint = "LoadCursorW", ExactSpelling = true)]
    private static extern IntPtr LoadCursor(IntPtr hInstance, IntPtr lpCursorName);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetIconInfo(IntPtr hIcon, out IconInfo piconinfo);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("gdi32.dll", ExactSpelling = true)]
    private static extern int DeleteObject(IntPtr ho);
}

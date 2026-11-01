using System.Buffers;
using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace RemoteDesk.Capture;

internal static class Win32ScreenCaptureNative
{
    private const int SmCxScreen = 0;
    private const int SmCyScreen = 1;
    private const int DesktopVertRes = 117;
    private const int DesktopHorzRes = 118;
    private const int StretchHalftone = 4;
    private const int SrcCopy = 0x00CC0020;
    private const uint WdaNone = 0x00000000;
    private const uint WdaExcludeFromCapture = 0x00000011;

    public static bool SetWindowCaptureExclusion(IntPtr hWnd, bool exclude) =>
        OperatingSystem.IsWindows() &&
        hWnd != IntPtr.Zero &&
        SetWindowDisplayAffinity(hWnd, exclude ? WdaExcludeFromCapture : WdaNone);

    public static (int Width, int Height) GetScreenDimensions()
    {
        if (!OperatingSystem.IsWindows())
        {
            return (SimulatedDesktopFrameSource.LiveWidth, SimulatedDesktopFrameSource.LiveHeight);
        }

        var hdcScreen = GetDC(IntPtr.Zero);
        if (hdcScreen == IntPtr.Zero)
        {
            return (Math.Max(1, GetSystemMetrics(SmCxScreen)), Math.Max(1, GetSystemMetrics(SmCyScreen)));
        }

        try
        {
            return ResolveScreenDimensions(hdcScreen);
        }
        finally
        {
            _ = ReleaseDC(IntPtr.Zero, hdcScreen);
        }
    }

    public static bool TryCaptureBgra32(Span<byte> destination, int width, int height)
    {
        if (width <= 0 || height <= 0 || destination.Length < width * height * 4)
        {
            return false;
        }

        var hdcScreen = GetDC(IntPtr.Zero);
        if (hdcScreen == IntPtr.Zero)
        {
            return false;
        }

        try
        {
            var (screenW, screenH) = ResolveScreenDimensions(hdcScreen);
            return screenW > 0 && screenH > 0 &&
                   CaptureFromScreenDc(hdcScreen, (screenW, screenH, width, height), destination);
        }
        finally
        {
            _ = ReleaseDC(IntPtr.Zero, hdcScreen);
        }
    }

    private static (int Width, int Height) ResolveScreenDimensions(IntPtr hdcScreen) =>
        (Math.Max(1, Math.Max(GetDeviceCaps(hdcScreen, DesktopHorzRes), GetSystemMetrics(SmCxScreen))),
         Math.Max(1, Math.Max(GetDeviceCaps(hdcScreen, DesktopVertRes), GetSystemMetrics(SmCyScreen))));

    private static bool CaptureFromScreenDc(
        IntPtr hdcScreen,
        (int ScreenW, int ScreenH, int Width, int Height) dims,
        Span<byte> destination)
    {
        var hdcMem = CreateCompatibleDC(hdcScreen);
        var hBitmap = CreateCompatibleBitmap(hdcScreen, dims.Width, dims.Height);
        if (hdcMem == IntPtr.Zero || hBitmap == IntPtr.Zero)
        {
            CleanupGdiObjects(hdcMem, hBitmap, IntPtr.Zero);
            return false;
        }

        var hOld = SelectObject(hdcMem, hBitmap);
        try
        {
            _ = SetStretchBltMode(hdcMem, StretchHalftone);
            _ = SetBrushOrgEx(hdcMem, 0, 0, IntPtr.Zero);
            var bltOk = StretchBlt(hdcMem, 0, 0, dims.Width, dims.Height, hdcScreen, 0, 0, dims.ScreenW, dims.ScreenH, SrcCopy);
            return bltOk && ReadBitmapBits(hdcMem, hBitmap, (dims.Width, dims.Height), destination);
        }
        finally
        {
            CleanupGdiObjects(hdcMem, hBitmap, hOld);
        }
    }

    private static bool ReadBitmapBits(
        IntPtr hdcMem,
        IntPtr hBitmap,
        (int Width, int Height) target,
        Span<byte> destination)
    {
        var byteCount = target.Width * target.Height * 4;
        var rented = ArrayPool<byte>.Shared.Rent(byteCount);
        try
        {
            var bmi = BuildTopDownBmiHeader(target.Width, target.Height);
            var lines = GetDIBits(hdcMem, hBitmap, 0, (uint)target.Height, rented, bmi, 0);
            if (lines <= 0 || !NormalizeAlphaAndVerifyNonEmpty(rented.AsSpan(0, byteCount)))
            {
                return false;
            }

            rented.AsSpan(0, byteCount).CopyTo(destination);
            return true;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented, clearArray: true);
        }
    }

    private static byte[] BuildTopDownBmiHeader(int width, int height)
    {
        var bmi = new byte[44];
        BinaryPrimitives.WriteInt32LittleEndian(bmi.AsSpan(0, 4), 40);
        BinaryPrimitives.WriteInt32LittleEndian(bmi.AsSpan(4, 4), width);
        BinaryPrimitives.WriteInt32LittleEndian(bmi.AsSpan(8, 4), -height);
        BinaryPrimitives.WriteInt16LittleEndian(bmi.AsSpan(12, 2), 1);
        BinaryPrimitives.WriteInt16LittleEndian(bmi.AsSpan(14, 2), 32);
        return bmi;
    }

    private static bool NormalizeAlphaAndVerifyNonEmpty(Span<byte> bgra)
    {
        var pixels = MemoryMarshal.Cast<byte, uint>(bgra);
        uint rgbMask = 0;
        for (var i = 0; i < pixels.Length; i++)
        {
            rgbMask |= pixels[i] & 0x00FFFFFFu;
            pixels[i] |= 0xFF000000u;
        }

        return rgbMask != 0;
    }

    private static void CleanupGdiObjects(IntPtr hdcMem, IntPtr hBitmap, IntPtr hOld)
    {
        if (hdcMem != IntPtr.Zero && hOld != IntPtr.Zero)
        {
            _ = SelectObject(hdcMem, hOld);
        }

        if (hBitmap != IntPtr.Zero)
        {
            _ = DeleteObject(hBitmap);
        }

        if (hdcMem != IntPtr.Zero)
        {
            _ = DeleteDC(hdcMem);
        }
    }

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern int GetSystemMetrics(int nIndex);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDc);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("gdi32.dll", ExactSpelling = true)]
    private static extern int GetDeviceCaps(IntPtr hdc, int index);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("gdi32.dll", ExactSpelling = true)]
    private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("gdi32.dll", ExactSpelling = true)]
    private static extern int DeleteDC(IntPtr hdc);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("gdi32.dll", ExactSpelling = true)]
    private static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int cx, int cy);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("gdi32.dll", ExactSpelling = true)]
    private static extern IntPtr SelectObject(IntPtr hdc, IntPtr h);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("gdi32.dll", ExactSpelling = true)]
    private static extern int DeleteObject(IntPtr ho);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("gdi32.dll", ExactSpelling = true)]
    private static extern int SetStretchBltMode(IntPtr hdc, int mode);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("gdi32.dll", ExactSpelling = true)]
    private static extern int SetBrushOrgEx(IntPtr hdc, int x, int y, IntPtr lppt);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("gdi32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool StretchBlt(
        IntPtr hdcDest,
        int xDest,
        int yDest,
        int wDest,
        int hDest,
        IntPtr hdcSrc,
        int xSrc,
        int ySrc,
        int wSrc,
        int hSrc,
        int rop);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("gdi32.dll", ExactSpelling = true)]
    private static extern int GetDIBits(
        IntPtr hdc,
        IntPtr hbm,
        uint start,
        uint cLines,
        [Out] byte[] lpvBits,
        byte[] lpbmi,
        uint usage);
}

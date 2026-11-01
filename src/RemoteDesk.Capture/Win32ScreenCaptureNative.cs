using System.Buffers;
using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace RemoteDesk.Capture;

internal static class Win32ScreenCaptureNative
{
    public static bool SetWindowCaptureExclusion(IntPtr hWnd, bool exclude) =>
        OperatingSystem.IsWindows() &&
        hWnd != IntPtr.Zero &&
        Win32ScreenCapturePInvoke.SetWindowDisplayAffinity(hWnd, exclude ? Win32ScreenCapturePInvoke.WdaExcludeFromCapture : Win32ScreenCapturePInvoke.WdaNone);

    public static (int Width, int Height) GetScreenDimensions()
    {
        if (!OperatingSystem.IsWindows())
        {
            return (SimulatedDesktopFrameSource.LiveWidth, SimulatedDesktopFrameSource.LiveHeight);
        }

        var hdcScreen = Win32ScreenCapturePInvoke.GetDC(IntPtr.Zero);
        if (hdcScreen == IntPtr.Zero)
        {
            return (Math.Max(1, Win32ScreenCapturePInvoke.GetSystemMetrics(Win32ScreenCapturePInvoke.SmCxScreen)), Math.Max(1, Win32ScreenCapturePInvoke.GetSystemMetrics(Win32ScreenCapturePInvoke.SmCyScreen)));
        }

        try
        {
            return ResolveScreenDimensions(hdcScreen);
        }
        finally
        {
            _ = Win32ScreenCapturePInvoke.ReleaseDC(IntPtr.Zero, hdcScreen);
        }
    }

    public static bool TryCaptureBgra32(Span<byte> destination, int width, int height) =>
        TryCaptureBgra32(destination, width, height, null);

    public static bool TryCaptureBgra32(Span<byte> destination, int width, int height, ScreenCaptureSurface? surface)
    {
        if (width <= 0 || height <= 0 || destination.Length < width * height * 4)
        {
            return false;
        }

        var hdcScreen = Win32ScreenCapturePInvoke.GetDC(IntPtr.Zero);
        if (hdcScreen == IntPtr.Zero)
        {
            return false;
        }

        try
        {
            var (screenW, screenH) = ResolveScreenDimensions(hdcScreen);
            return screenW > 0 && screenH > 0 &&
                   CaptureFromScreenDc(hdcScreen, (screenW, screenH, width, height), destination, surface);
        }
        finally
        {
            _ = Win32ScreenCapturePInvoke.ReleaseDC(IntPtr.Zero, hdcScreen);
        }
    }

    private static (int Width, int Height) ResolveScreenDimensions(IntPtr hdcScreen) =>
        (Math.Max(1, Math.Max(Win32ScreenCapturePInvoke.GetDeviceCaps(hdcScreen, Win32ScreenCapturePInvoke.DesktopHorzRes), Win32ScreenCapturePInvoke.GetSystemMetrics(Win32ScreenCapturePInvoke.SmCxScreen))),
         Math.Max(1, Math.Max(Win32ScreenCapturePInvoke.GetDeviceCaps(hdcScreen, Win32ScreenCapturePInvoke.DesktopVertRes), Win32ScreenCapturePInvoke.GetSystemMetrics(Win32ScreenCapturePInvoke.SmCyScreen))));

    private static bool CaptureFromScreenDc(
        IntPtr hdcScreen,
        (int ScreenW, int ScreenH, int Width, int Height) dims,
        Span<byte> destination,
        ScreenCaptureSurface? surface)
    {
        if (surface is not null)
        {
            return CaptureWithSurface(hdcScreen, dims, destination, surface);
        }

        return CaptureWithTransientObjects(hdcScreen, dims, destination);
    }

    private static bool CaptureWithSurface(
        IntPtr hdcScreen,
        (int ScreenW, int ScreenH, int Width, int Height) dims,
        Span<byte> destination,
        ScreenCaptureSurface surface)
    {
        if (!surface.EnsureSurface(hdcScreen, dims.Width, dims.Height))
        {
            return false;
        }

        var bltOk = BlitScreenToMemory(surface.MemoryDc, hdcScreen, dims);
        return bltOk && ReadBitmapBits(surface.MemoryDc, surface.BitmapHandle, (dims.Width, dims.Height), destination);
    }

    private static bool CaptureWithTransientObjects(
        IntPtr hdcScreen,
        (int ScreenW, int ScreenH, int Width, int Height) dims,
        Span<byte> destination)
    {
        var hdcMem = Win32ScreenCapturePInvoke.CreateCompatibleDC(hdcScreen);
        var hBitmap = Win32ScreenCapturePInvoke.CreateCompatibleBitmap(hdcScreen, dims.Width, dims.Height);
        if (hdcMem == IntPtr.Zero || hBitmap == IntPtr.Zero)
        {
            CleanupGdiObjects(hdcMem, hBitmap, IntPtr.Zero);
            return false;
        }

        var hOld = Win32ScreenCapturePInvoke.SelectObject(hdcMem, hBitmap);
        try
        {
            var bltOk = BlitScreenToMemory(hdcMem, hdcScreen, dims);
            return bltOk && ReadBitmapBits(hdcMem, hBitmap, (dims.Width, dims.Height), destination);
        }
        finally
        {
            CleanupGdiObjects(hdcMem, hBitmap, hOld);
        }
    }

    private static bool BlitScreenToMemory(
        IntPtr hdcMem,
        IntPtr hdcScreen,
        (int ScreenW, int ScreenH, int Width, int Height) dims)
    {
        if (dims.Width == dims.ScreenW && dims.Height == dims.ScreenH)
        {
            return Win32ScreenCapturePInvoke.BitBlt(hdcMem, 0, 0, dims.Width, dims.Height, hdcScreen, 0, 0, Win32ScreenCapturePInvoke.RopSrcCopyCapture);
        }

        _ = Win32ScreenCapturePInvoke.SetStretchBltMode(hdcMem, Win32ScreenCapturePInvoke.StretchHalftone);
        _ = Win32ScreenCapturePInvoke.SetBrushOrgEx(hdcMem, 0, 0, IntPtr.Zero);
        return Win32ScreenCapturePInvoke.StretchBlt(hdcMem, 0, 0, dims.Width, dims.Height, hdcScreen, 0, 0, dims.ScreenW, dims.ScreenH, Win32ScreenCapturePInvoke.RopSrcCopyCapture);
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
            var lines = Win32ScreenCapturePInvoke.GetDIBits(hdcMem, hBitmap, 0, (uint)target.Height, rented, bmi, 0);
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
            _ = Win32ScreenCapturePInvoke.SelectObject(hdcMem, hOld);
        }

        if (hBitmap != IntPtr.Zero)
        {
            _ = Win32ScreenCapturePInvoke.DeleteObject(hBitmap);
        }

        if (hdcMem != IntPtr.Zero)
        {
            _ = Win32ScreenCapturePInvoke.DeleteDC(hdcMem);
        }
    }

    internal static IntPtr CreateCompatibleDc(IntPtr hdc) => Win32ScreenCapturePInvoke.CreateCompatibleDC(hdc);

    internal static IntPtr CreateCompatibleBmp(IntPtr hdc, int cx, int cy) => Win32ScreenCapturePInvoke.CreateCompatibleBitmap(hdc, cx, cy);

    internal static IntPtr SelectGdiObject(IntPtr hdc, IntPtr h) => Win32ScreenCapturePInvoke.SelectObject(hdc, h);

    internal static int DeleteGdiObject(IntPtr ho) => Win32ScreenCapturePInvoke.DeleteObject(ho);

    internal static int DeleteDc(IntPtr hdc) => Win32ScreenCapturePInvoke.DeleteDC(hdc);
}

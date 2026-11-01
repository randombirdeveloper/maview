using RemoteDesk.Infrastructure;

namespace RemoteDesk.Capture;

internal sealed class ScreenCaptureSurface : DisposableBase
{
    private IntPtr _hdcMem;
    private IntPtr _hBitmap;
    private IntPtr _hOld;
    private int _width;
    private int _height;

    public IntPtr MemoryDc => _hdcMem;

    public IntPtr BitmapHandle => _hBitmap;

    public int Width => _width;

    public int Height => _height;

    public bool EnsureSurface(IntPtr hdcScreen, int width, int height)
    {
        ThrowIfDisposed();
        if (_hdcMem != IntPtr.Zero && _hBitmap != IntPtr.Zero && _width == width && _height == height)
        {
            return true;
        }

        DisposeGdiObjects();
        _hdcMem = Win32ScreenCaptureNative.CreateCompatibleDc(hdcScreen);
        _hBitmap = Win32ScreenCaptureNative.CreateCompatibleBmp(hdcScreen, width, height);
        if (_hdcMem == IntPtr.Zero || _hBitmap == IntPtr.Zero)
        {
            DisposeGdiObjects();
            return false;
        }

        _hOld = Win32ScreenCaptureNative.SelectGdiObject(_hdcMem, _hBitmap);
        _width = width;
        _height = height;
        return true;
    }

    protected override void DisposeManaged() => DisposeGdiObjects();

    private void DisposeGdiObjects()
    {
        if (_hdcMem != IntPtr.Zero && _hOld != IntPtr.Zero)
        {
            _ = Win32ScreenCaptureNative.SelectGdiObject(_hdcMem, _hOld);
            _hOld = IntPtr.Zero;
        }

        if (_hBitmap != IntPtr.Zero)
        {
            _ = Win32ScreenCaptureNative.DeleteGdiObject(_hBitmap);
            _hBitmap = IntPtr.Zero;
        }

        if (_hdcMem != IntPtr.Zero)
        {
            _ = Win32ScreenCaptureNative.DeleteDc(_hdcMem);
            _hdcMem = IntPtr.Zero;
        }

        _width = 0;
        _height = 0;
    }
}

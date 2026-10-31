using System.Buffers;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Infrastructure;

internal sealed class WindowTrayCoordinator
{
    private const int IconSize = 32;
    private readonly Window _window;
    private readonly DesktopAppServices _services;

    public WindowTrayCoordinator(Window window, DesktopAppServices services)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(services);
        _window = window;
        _services = services;
        _window.Icon = CreateBrandWindowIcon(services.ThemeService.CurrentTheme);
    }

    public void SyncTaskbarVisibility() =>
        _window.ShowInTaskbar = !(_window.WindowState == WindowState.Minimized && _services.Preferences.IsMinimizeToTrayEnabled);

    public void Refresh(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        _window.Icon = CreateBrandWindowIcon(theme);
        SyncTaskbarVisibility();
    }

    public void RestoreWindow()
    {
        _window.ShowInTaskbar = true;
        if (_window.WindowState == WindowState.Minimized)
        {
            _window.WindowState = WindowState.Normal;
        }

        _window.Activate();
    }

    public static WindowIcon? CreateBrandWindowIcon(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        if (Avalonia.Application.Current is null) { return null; }
        using var bmp = new WriteableBitmap(
            new PixelSize(IconSize, IconSize),
            new Vector(96, 96),
            PixelFormat.Bgra8888,
            AlphaFormat.Premul);
        var byteCount = IconSize * IconSize * 4;
        var buffer = ArrayPool<byte>.Shared.Rent(byteCount);
        try
        {
            FillIconPixels(buffer.AsSpan(0, byteCount), theme);
            using var fb = bmp.Lock();
            Marshal.Copy(buffer, 0, fb.Address, byteCount);
            return new WindowIcon(bmp);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
        }
    }

    public static void FillIconPixels(Span<byte> buffer, ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        var bg = theme.GetColor(ThemeToken.Primary);
        var fg = theme.GetColor(ThemeToken.OnPrimary);
        for (var y = 0; y < IconSize; y++)
        {
            for (var x = 0; x < IconSize; x++)
            {
                var offset = ((y * IconSize) + x) * 4;
                var isGlyph = IsMonitorGlyphPixel(x, y);
                var c = isGlyph ? fg : bg;
                buffer[offset] = c.Blue;
                buffer[offset + 1] = c.Green;
                buffer[offset + 2] = c.Red;
                buffer[offset + 3] = 255;
            }
        }
    }

    private static bool IsMonitorGlyphPixel(int x, int y)
    {
        var inBezel = x is >= 6 and <= 25 && y is >= 7 and <= 20;
        var inScreenHole = x is >= 9 and <= 22 && y is >= 10 and <= 17;
        var inStand = (x is >= 14 and <= 17 && y is >= 21 and <= 23) ||
                      (x is >= 10 and <= 21 && y is >= 24 and <= 25);
        return (inBezel && !inScreenHole) || inStand;
    }
}

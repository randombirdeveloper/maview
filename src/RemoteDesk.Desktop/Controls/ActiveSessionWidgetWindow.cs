using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Theming.Composition;

namespace RemoteDesk.Desktop.Controls;

internal sealed class ActiveSessionWidgetWindow : Window
{
    private const int DefaultWidgetWidth = 352;
    private const int DefaultWidgetHeight = 142;
    private const int ScreenMargin = 18;
    private readonly ActiveSessionController _controller;
    private readonly ActiveSessionBanner _banner;

    public ActiveSessionWidgetWindow(ActiveSessionController controller, Action onOpenStage)
    {
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(onOpenStage);
        _controller = controller;
        _banner = new ActiveSessionBanner(controller, onOpenStage);
        _banner.ConfigureAsFloatingWidget(ScheduleBottomRightAnchor);
        ConfigureFloatingShell();
    }

    public static (int X, int Y) CalculateBottomRightPosition(
        (int X, int Y, int Width, int Height) workArea,
        (int Width, int Height) widgetPixelSize,
        int margin = ScreenMargin)
    {
        var w = Math.Max(220, widgetPixelSize.Width);
        var h = Math.Max(48, widgetPixelSize.Height);
        var rightEdge = workArea.X + workArea.Width - w - margin;
        var bottomEdge = workArea.Y + workArea.Height - h - margin;
        var clampedX = Math.Max(workArea.X + margin, rightEdge);
        var clampedY = Math.Max(workArea.Y + margin, bottomEdge);
        return (clampedX, clampedY);
    }

    public void SyncWidget(ILocalizer localizer, ThemeDefinition theme, bool isOnStageTab)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        ArgumentNullException.ThrowIfNull(theme);
        _banner.RefreshBanner(localizer, theme, isOnStageTab);
        if (_controller.ActiveSession is null)
        {
            HideIfVisible();
            return;
        }

        ShowAndAnchor();
    }

    private void ConfigureFloatingShell()
    {
        SystemDecorations = SystemDecorations.None;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        CanResize = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        Background = Brushes.Transparent;
        Content = _banner;
        Opened += OnWidgetOpened;
        SizeChanged += (_, _) => AnchorToBottomRight();
        PointerPressed += OnWidgetPointerPressed;
    }

    private void OnWidgetOpened(object? sender, EventArgs e)
    {
        var handle = TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
        if (handle != IntPtr.Zero)
        {
            _controller.AttachHostWindow(handle);
        }

        AnchorToBottomRight();
    }

    private void OnWidgetPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            BeginMoveDrag(e);
        }
    }

    private void ShowAndAnchor()
    {
        if (!IsVisible)
        {
            Show();
        }

        ScheduleBottomRightAnchor();
    }

    private void HideIfVisible()
    {
        if (IsVisible)
        {
            Hide();
        }
    }

    private void ScheduleBottomRightAnchor() =>
        Dispatcher.UIThread.Post(AnchorToBottomRight, DispatcherPriority.Loaded);

    private void AnchorToBottomRight()
    {
        var primary = Screens.Primary ?? (Screens.All.Count > 0 ? Screens.All[0] : null);
        if (primary is null)
        {
            return;
        }

        var scale = RenderScaling > 0 ? RenderScaling : primary.Scaling;
        var logicalW = Bounds.Width > 10 ? Bounds.Width : DefaultWidgetWidth;
        var logicalH = Bounds.Height > 10 ? Bounds.Height : DefaultWidgetHeight;
        var pxSize = ((int)Math.Ceiling(logicalW * scale), (int)Math.Ceiling(logicalH * scale));
        var area = primary.WorkingArea;
        var (x, y) = CalculateBottomRightPosition((area.X, area.Y, area.Width, area.Height), pxSize);
        Position = new PixelPoint(x, y);
    }
}

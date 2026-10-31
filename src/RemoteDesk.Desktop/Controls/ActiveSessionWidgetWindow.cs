using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Domain;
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
    private SessionId? _activeSessionId;
    private bool _isUserMoved;
    private bool _allowShutdown;

    public ActiveSessionWidgetWindow(ActiveSessionController controller, Action onOpenStage)
    {
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(onOpenStage);
        _controller = controller;
        _banner = new ActiveSessionBanner(controller, onOpenStage);
        _banner.ConfigureAsFloatingWidget(ScheduleBottomRightAnchorIfPinned);
        ConfigureFloatingShell();
    }

    public bool IsUserMoved => _isUserMoved;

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

    public void MarkUserMoved() => _isUserMoved = true;

    public void Shutdown()
    {
        _allowShutdown = true;
        Close();
    }

    public void SyncWidget(ILocalizer localizer, ThemeDefinition theme, bool isOnStageTab)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        ArgumentNullException.ThrowIfNull(theme);
        _banner.RefreshBanner(localizer, theme, isOnStageTab);
        var session = _controller.ActiveSession;
        if (session is null)
        {
            _activeSessionId = null;
            _isUserMoved = false;
            HideIfVisible();
            return;
        }

        if (_activeSessionId != session.Id)
        {
            _activeSessionId = session.Id;
            _isUserMoved = false;
        }

        ShowAndAnchorIfNeeded();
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
        SizeChanged += (_, _) => { if (!_isUserMoved) { AnchorToBottomRight(); } };
        PointerPressed += OnWidgetPointerPressed;
        Closing += OnWidgetClosing;
    }

    private void OnWidgetOpened(object? sender, EventArgs e)
    {
        var handle = TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
        if (handle != IntPtr.Zero)
        {
            _controller.AttachHostWindow(handle);
        }

        if (!_isUserMoved)
        {
            AnchorToBottomRight();
        }
    }

    private void OnWidgetPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.Handled && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _isUserMoved = true;
            BeginMoveDrag(e);
        }
    }

    private void OnWidgetClosing(object? sender, WindowClosingEventArgs e)
    {
        if (!_allowShutdown)
        {
            e.Cancel = true;
            HideIfVisible();
        }
    }

    private void ShowAndAnchorIfNeeded()
    {
        if (!IsVisible)
        {
            Show();
        }

        ScheduleBottomRightAnchorIfPinned();
    }

    private void HideIfVisible()
    {
        if (IsVisible)
        {
            Hide();
        }
    }

    private void ScheduleBottomRightAnchorIfPinned()
    {
        if (!_isUserMoved)
        {
            Dispatcher.UIThread.Post(AnchorToBottomRight, DispatcherPriority.Loaded);
        }
    }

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

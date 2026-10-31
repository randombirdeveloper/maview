using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Input;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Views;

internal sealed class LiveSessionStagePanel : Border
{
    private readonly ActiveSessionController _controller;
    private readonly SessionSideDrawer _sideDrawer;
    private readonly LiveFrameCanvasRenderer _canvasRenderer = new();
    private readonly DispatcherTimer _frameTimer;
    private readonly Border _idleCard = new() { CornerRadius = new CornerRadius(12), Padding = new Thickness(28), BorderThickness = new Thickness(1) };
    private readonly Grid _activeStageGrid = new() { RowDefinitions = new RowDefinitions("Auto,*"), RowSpacing = 10, IsVisible = false };
    private readonly Grid _headerGrid = new() { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 12, RowSpacing = 8 };
    private readonly WrapPanel _headerLeftWrap = new() { Orientation = Orientation.Horizontal, ClipToBounds = true, VerticalAlignment = VerticalAlignment.Center };
    private readonly WrapPanel _headerActionsWrap = new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
    private readonly Grid _bodyGrid = new() { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 14, RowSpacing = 12 };
    private readonly Border _screenViewport = new() { CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1.5), Padding = new Thickness(3), MinHeight = 360, ClipToBounds = true, Focusable = true };
    private readonly Border _telemetryBadge = new() { CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 5), Margin = new Thickness(0, 0, 10, 4), VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _stageTitle = new() { FontSize = 18, FontWeight = FontWeight.Bold, Margin = new Thickness(0, 0, 10, 4), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _telemetryText = new() { FontSize = 12, FontWeight = FontWeight.SemiBold };
    private readonly TextBlock _inputFeedbackText = new() { FontSize = 12, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 0, 8, 4), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _idleTitle = new() { FontSize = 17, FontWeight = FontWeight.Bold, HorizontalAlignment = HorizontalAlignment.Center, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _idleDesc = new() { FontSize = 13, TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Button _toggleDrawerBtn = new() { Padding = new Thickness(12, 7), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 8, 4) };
    private readonly Button _toggleAccessBtn = new() { Padding = new Thickness(12, 7), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 8, 4) };
    private readonly Button _snapshotBtn = new() { Padding = new Thickness(12, 7), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 8, 4) };
    private readonly Button _disconnectBtn = new() { Padding = new Thickness(14, 7), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 0, 4) };
    private readonly Image _screenImage;
    private readonly PathIcon _idleIcon;
    private RemoteDesk.Domain.SessionId? _lastSessionId;
    private ILocalizer? _localizer;
    private ThemeDefinition? _theme;
    private double _availableWidth = 960;
    private (int Mode, bool Pressed, bool Dragging, bool DrawerOpen, bool Rendering) _state;
    private string _lastKeyName = string.Empty;
    private (int X, int Y) _dragStart;
    private long _lastDragCaptureTick;

    public LiveSessionStagePanel(ActiveSessionController controller)
    {
        ArgumentNullException.ThrowIfNull(controller);
        (_controller, _sideDrawer) = (controller, new SessionSideDrawer(controller));
        (_idleIcon, _screenImage) = (VectorIconFactory.Create(LucideIconKind.Monitor, 32, Brushes.White), new Image { Source = _canvasRenderer.Bitmap, Stretch = Stretch.Uniform });
        _telemetryBadge.Child = _telemetryText;
        (CornerRadius, Padding, BorderThickness) = (new CornerRadius(16), new Thickness(18, 16), new Thickness(1));
        _frameTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(28) };
        _frameTimer.Tick += async (_, _) => await RenderNextFrameAsync().ConfigureAwait(true);
        WireStageActions();
        BuildStageHierarchy();
    }

    public void ApplyResponsiveLayout(double availableWidth)
    {
        _availableWidth = availableWidth;
        UpdateHeaderLayout();
        UpdateBodyLayout();
    }

    public void RefreshStage(ILocalizer localizer, ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        ArgumentNullException.ThrowIfNull(theme);
        (_localizer, _theme) = (localizer, theme);
        if (_controller.ActiveSession?.Id != _lastSessionId) { _lastSessionId = _controller.ActiveSession?.Id; _state = (0, false, false, _state.DrawerOpen, _state.Rendering); }
        var active = _controller.ActiveSession is not null;
        (_idleCard.IsVisible, _activeStageGrid.IsVisible) = (!active, active);
        RenderOptions.SetBitmapInterpolationMode(_screenImage, _controller.IsHardwareAccelerationEnabled ? BitmapInterpolationMode.HighQuality : BitmapInterpolationMode.LowQuality);
        _sideDrawer.RefreshDrawer(localizer, theme);
        _sideDrawer.IsVisible = _state.DrawerOpen && _sideDrawer.IsVisible;
        ApplyResponsiveLayout(_availableWidth);
        SyncTimer(active);
        ApplyLocalization(localizer);
        ApplyTheme(theme);
    }

    public void ApplyLocalization(ILocalizer localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        _localizer = localizer;
        (_idleTitle.Text, _idleDesc.Text) = (localizer[CommonKeys.LiveStageIdleTitle], localizer[CommonKeys.LiveStageIdleDesc]);
        (_toggleDrawerBtn.Content, _toggleAccessBtn.Content) = (localizer[CommonKeys.LiveToggleDrawer], localizer[CommonKeys.LiveToggleControl]);
        (_snapshotBtn.Content, _disconnectBtn.Content) = (localizer[CommonKeys.LiveCaptureSnapshot], localizer[CommonKeys.ActionDisconnect]);
        _sideDrawer.ApplyLocalization(localizer);
        UpdateActiveTexts(localizer);
    }

    public void ApplyTheme(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        _theme = theme;
        (Background, BorderBrush) = (ThemeBrushMap.Resolve(theme, ThemeToken.Surface), ThemeBrushMap.Resolve(theme, _controller.ActiveSession is not null ? ThemeToken.Primary : ThemeToken.Border));
        StyleIdleAndViewport(theme);
        StyleToolbarAndButtons(theme);
        _sideDrawer.ApplyTheme(theme);
    }

    private void WireStageActions()
    {
        _screenViewport.Cursor = new Cursor(StandardCursorType.Arrow);
        _toggleDrawerBtn.Click += (_, _) => { _state.DrawerOpen = !_state.DrawerOpen; if (_localizer is not null && _theme is not null) { RefreshStage(_localizer, _theme); } };
        _toggleAccessBtn.Click += async (_, _) => { _state.Mode = 0; await _controller.ToggleActiveAccessLevelAsync(CancellationToken.None).ConfigureAwait(true); };
        _snapshotBtn.Click += async (_, _) => { await _controller.CaptureSnapshotAsync(CancellationToken.None).ConfigureAwait(true); _state.Mode = 2; if (_localizer is not null) { UpdateActiveTexts(_localizer); } };
        _disconnectBtn.Click += async (_, _) => await _controller.DisconnectActiveAsync(CancellationToken.None).ConfigureAwait(true);
        _screenViewport.PointerPressed += OnViewportPointerPressed;
        _screenViewport.PointerMoved += OnViewportPointerMoved;
        _screenViewport.PointerReleased += OnViewportPointerReleased;
        _screenViewport.PointerWheelChanged += (_, e) => { e.Handled = true; _ = _controller.TryInjectPointer(MapPointerToLiveCoords(e.GetPosition(_screenImage)), InputActionKind.MouseWheel, (int)(e.Delta.Y * 120)); _ = RenderNextFrameAsync(); };
        _screenViewport.KeyDown += OnViewportKeyDown;
        _screenViewport.KeyUp += (_, e) => { _ = _controller.TryInjectKey(AvaloniaKeyMapper.ToVirtualKey(e.Key), isKeyDown: false); e.Handled = true; };
    }

    private void BuildStageHierarchy()
    {
        _idleCard.Child = new StackPanel { Spacing = 10, HorizontalAlignment = HorizontalAlignment.Center, Children = { _idleIcon, _idleTitle, _idleDesc } };
        _screenViewport.Child = _screenImage;
        _bodyGrid.Children.AddRange([_screenViewport, _sideDrawer]);
        _headerLeftWrap.Children.AddRange([_stageTitle, _telemetryBadge, _inputFeedbackText]);
        _headerActionsWrap.Children.AddRange([_toggleDrawerBtn, _toggleAccessBtn, _snapshotBtn, _disconnectBtn]);
        _headerGrid.Children.AddRange([_headerLeftWrap, _headerActionsWrap]);
        ApplyResponsiveLayout(_availableWidth);
        Grid.SetRow(_headerGrid, 0);
        Grid.SetRow(_bodyGrid, 1);
        _activeStageGrid.Children.AddRange([_headerGrid, _bodyGrid]);
        Child = new Grid { Children = { _idleCard, _activeStageGrid } };
    }

    private void UpdateHeaderLayout()
    {
        var stack = _availableWidth < 860;
        (_headerGrid.ColumnDefinitions, _headerGrid.RowDefinitions) = (new ColumnDefinitions(stack ? "*" : "*,Auto"), new RowDefinitions(stack ? "Auto,Auto" : "Auto"));
        Grid.SetColumn(_headerLeftWrap, 0);
        Grid.SetRow(_headerLeftWrap, 0);
        Grid.SetColumn(_headerActionsWrap, stack ? 0 : 1);
        Grid.SetRow(_headerActionsWrap, stack ? 1 : 0);
    }

    private void UpdateBodyLayout()
    {
        var stack = _availableWidth < 740;
        _sideDrawer.SetStackedMode(stack);
        var showDrawer = _state.DrawerOpen && _sideDrawer.IsVisible;
        var beside = !stack && showDrawer;
        var viewportWidth = Math.Max(320, _availableWidth - (beside ? 310 : 36));
        _screenViewport.MinHeight = Math.Clamp(viewportWidth * 9.0 / 16.0, 280, 500);
        (_bodyGrid.ColumnDefinitions, _bodyGrid.RowDefinitions) = (new ColumnDefinitions(beside ? "*,Auto" : "*"), new RowDefinitions(stack && showDrawer ? "*,Auto" : "*"));
        Grid.SetColumn(_screenViewport, 0);
        Grid.SetRow(_screenViewport, 0);
        Grid.SetColumn(_sideDrawer, beside ? 1 : 0);
        Grid.SetRow(_sideDrawer, stack && showDrawer ? 1 : 0);
    }

    private void UpdateActiveTexts(ILocalizer localizer)
    {
        var peerName = _controller.ActiveSession?.Peer.Name.Value ?? localizer[CommonKeys.AppTitle];
        _stageTitle.Text = localizer.Format(CommonKeys.LiveStageTitle, new Dictionary<string, object?>(StringComparer.Ordinal) { ["peer"] = peerName });
        var snap = _controller.GetTelemetrySnapshot();
        _telemetryText.Text = localizer.Format(CommonKeys.LiveTelemetryFormat, new Dictionary<string, object?>(StringComparer.Ordinal) { ["fps"] = snap.Fps, ["kb"] = snap.KilobytesPerSecond });
        UpdateFeedbackLabel(localizer);
    }

    private void UpdateFeedbackLabel(ILocalizer localizer)
    {
        _inputFeedbackText.Text = FormatFeedbackText(localizer);
        if (_theme is not null) { UpdateFeedbackForeground(_theme); }
    }

    private string FormatFeedbackText(ILocalizer localizer)
    {
        if (_state.Mode == 2) { return localizer[CommonKeys.LiveSnapshotSaved]; }
        if (_controller.GetActiveAccessLevel() != RemoteDesk.Domain.SessionAccessLevel.FullControl) { return localizer[CommonKeys.LiveInputBlocked]; }
        if (_state.Mode == 1) { return localizer.Format(CommonKeys.LiveKeyInjected, new Dictionary<string, object?>(StringComparer.Ordinal) { ["key"] = _lastKeyName }); }
        var (cx, cy) = _controller.LastCursorPosition;
        var key = _state.Mode == 4 ? CommonKeys.LivePointerDrag : (_state.Mode == 3 ? CommonKeys.LivePointerClick : CommonKeys.LiveInputGranted);
        return localizer.Format(key, new Dictionary<string, object?>(StringComparer.Ordinal) { ["x"] = Math.Max(0, cx), ["y"] = Math.Max(0, cy) });
    }

    private void StyleIdleAndViewport(ThemeDefinition theme)
    {
        (_idleCard.Background, _idleCard.BorderBrush) = (ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated), ThemeBrushMap.Resolve(theme, ThemeToken.Border));
        _idleIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        (_idleTitle.Foreground, _idleDesc.Foreground) = (ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary), ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary));
        (_screenViewport.Background, _screenViewport.BorderBrush) = (ThemeBrushMap.Resolve(theme, ThemeToken.Background), ThemeBrushMap.Resolve(theme, ThemeToken.Primary));
    }

    private void StyleToolbarAndButtons(ThemeDefinition theme)
    {
        _stageTitle.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        (_telemetryBadge.Background, _telemetryText.Foreground) = (ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle), ThemeBrushMap.Resolve(theme, ThemeToken.Primary));
        UpdateFeedbackForeground(theme);
        _toggleDrawerBtn.Background = ThemeBrushMap.Resolve(theme, _state.DrawerOpen ? ThemeToken.PrimarySubtle : ThemeToken.SurfaceElevated);
        _toggleDrawerBtn.Foreground = ThemeBrushMap.Resolve(theme, _state.DrawerOpen ? ThemeToken.Primary : ThemeToken.TextPrimary);
        (_toggleAccessBtn.Background, _toggleAccessBtn.Foreground) = (ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated), ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary));
        (_snapshotBtn.Background, _snapshotBtn.Foreground) = (ThemeBrushMap.Resolve(theme, ThemeToken.Primary), ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary));
        (_disconnectBtn.Background, _disconnectBtn.Foreground) = (ThemeBrushMap.Resolve(theme, ThemeToken.Danger), ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary));
    }

    private void UpdateFeedbackForeground(ThemeDefinition theme) =>
        _inputFeedbackText.Foreground = ThemeBrushMap.Resolve(theme, _state.Mode == 2 || _controller.GetActiveAccessLevel() == RemoteDesk.Domain.SessionAccessLevel.FullControl ? ThemeToken.Success : ThemeToken.Warning);

    private void SyncTimer(bool shouldRun)
    {
        _frameTimer.Interval = TimeSpan.FromMilliseconds(_controller.GetFrameIntervalMilliseconds());
        if (shouldRun && !_frameTimer.IsEnabled) { _frameTimer.Start(); _ = RenderNextFrameAsync(); }
        else if (!shouldRun && _frameTimer.IsEnabled) { _frameTimer.Stop(); }
    }

    private async Task RenderNextFrameAsync()
    {
        if (_state.Rendering || _controller.ActiveSession is null) { return; }
        _state.Rendering = true;
        try
        {
            using var lease = await _controller.CaptureLiveFrameAsync(CancellationToken.None).ConfigureAwait(true);
            var drawSelection = _state.Dragging && !_controller.IsWindowDragActive;
            _canvasRenderer.UpdateFrame(lease.Memory.Span, _controller.LastCursorPosition, (drawSelection, _dragStart.X, _dragStart.Y, _state.Pressed));
            if (_localizer is not null) { UpdateActiveTexts(_localizer); }
            _screenImage.InvalidateVisual();
        }
        finally { _state.Rendering = false; }
    }

    private void OnViewportPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        _screenViewport.Focus();
        e.Pointer.Capture(_screenViewport);
        e.Handled = true;
        var pos = MapPointerToLiveCoords(e.GetPosition(_screenImage));
        var props = e.GetCurrentPoint(_screenImage).Properties;
        var kind = props.IsRightButtonPressed ? InputActionKind.RightButtonDown : (e.ClickCount >= 2 ? InputActionKind.LeftDoubleClick : InputActionKind.LeftButtonDown);
        (_state.Pressed, _state.Dragging, _dragStart, _state.Mode) = (true, false, pos, 3);
        DispatchPointerAndRedraw(pos, kind, forceFrameCapture: true);
    }

    private void OnViewportPointerMoved(object? sender, PointerEventArgs e)
    {
        var pos = MapPointerToLiveCoords(e.GetPosition(_screenImage));
        var props = e.GetCurrentPoint(_screenImage).Properties;
        (_state.Pressed, _state.Dragging) = (props.IsLeftButtonPressed || props.IsRightButtonPressed, props.IsLeftButtonPressed);
        if (_state.Dragging) { _state.Mode = 4; }
        var shouldCapture = _state.Dragging && Environment.TickCount64 - _lastDragCaptureTick >= 22;
        if (shouldCapture) { _lastDragCaptureTick = Environment.TickCount64; }
        DispatchPointerAndRedraw(pos, _state.Dragging ? InputActionKind.LeftButtonDrag : InputActionKind.PointerMove, shouldCapture);
    }

    private void OnViewportPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        e.Pointer.Capture(null);
        e.Handled = true;
        var pos = MapPointerToLiveCoords(e.GetPosition(_screenImage));
        var kind = e.InitialPressMouseButton == MouseButton.Right ? InputActionKind.RightButtonUp : InputActionKind.LeftButtonUp;
        (_state.Pressed, _state.Dragging, _state.Mode) = (false, false, 3);
        DispatchPointerAndRedraw(pos, kind, forceFrameCapture: true);
    }

    private void OnViewportKeyDown(object? sender, KeyEventArgs e)
    {
        e.Handled = true;
        if (_localizer is null) { return; }
        _ = _controller.TryInjectKey(AvaloniaKeyMapper.ToVirtualKey(e.Key), isKeyDown: true);
        (_lastKeyName, _state.Mode) = (e.Key.ToString(), 1);
        UpdateFeedbackLabel(_localizer);
        _ = RenderNextFrameAsync();
    }

    private void DispatchPointerAndRedraw((int X, int Y) pos, InputActionKind kind, bool forceFrameCapture)
    {
        _ = _controller.TryInjectPointer(pos, kind);
        var drawSelection = _state.Dragging && !_controller.IsWindowDragActive;
        _canvasRenderer.RedrawOverlay(_controller.LastCursorPosition, (drawSelection, _dragStart.X, _dragStart.Y, _state.Pressed));
        if (_localizer is not null && kind != InputActionKind.PointerMove) { UpdateFeedbackLabel(_localizer); }
        _screenImage.InvalidateVisual();
        if (forceFrameCapture) { _ = RenderNextFrameAsync(); }
    }

    private (int X, int Y) MapPointerToLiveCoords(Point pt)
    {
        var bounds = _screenImage.Bounds.Width > 1 ? _screenImage.Bounds : _screenViewport.Bounds;
        var rx = (int)Math.Clamp(bounds.Width > 1 ? pt.X / bounds.Width * LiveFrameCanvasRenderer.Width : pt.X, 0, LiveFrameCanvasRenderer.Width - 1);
        var ry = (int)Math.Clamp(bounds.Height > 1 ? pt.Y / bounds.Height * LiveFrameCanvasRenderer.Height : pt.Y, 0, LiveFrameCanvasRenderer.Height - 1);
        return (rx, ry);
    }
}

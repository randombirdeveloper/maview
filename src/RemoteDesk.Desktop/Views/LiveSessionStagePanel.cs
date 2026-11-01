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
    private readonly Action? _onRequestConnectTab;
    private readonly SessionSideDrawer _sideDrawer;
    private readonly LiveFrameCanvasRenderer _canvasRenderer = new();
    private readonly DispatcherTimer _frameTimer;
    private readonly Border _idleCard = new() { CornerRadius = new CornerRadius(14), Padding = new Thickness(32, 28), BorderThickness = new Thickness(1), MaxWidth = 520, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private readonly Grid _activeStageGrid = new() { RowDefinitions = new RowDefinitions("Auto,*"), RowSpacing = 10, IsVisible = false };
    private readonly Grid _headerGrid = new() { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 12, RowSpacing = 8 };
    private readonly WrapPanel _headerLeftWrap = new() { Orientation = Orientation.Horizontal, ClipToBounds = true, VerticalAlignment = VerticalAlignment.Center };
    private readonly WrapPanel _headerActionsWrap = new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
    private readonly Grid _bodyGrid = new() { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 14, RowSpacing = 12 };
    private readonly Border _screenViewport = new() { CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1.5), Padding = new Thickness(4), MinHeight = 360, HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch, ClipToBounds = true, Focusable = true };
    private readonly Border _telemetryBadge = new() { CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 5), Margin = new Thickness(0, 0, 10, 4), VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _stageTitle = new() { FontSize = 18, FontWeight = FontWeight.Bold, Margin = new Thickness(0, 0, 10, 4), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _telemetryText = new() { FontSize = 12, FontWeight = FontWeight.SemiBold };
    private readonly TextBlock _inputFeedbackText = new() { FontSize = 12, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 0, 8, 4), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _idleTitle = new() { FontSize = 18, FontWeight = FontWeight.Bold, HorizontalAlignment = HorizontalAlignment.Center, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _idleDesc = new() { FontSize = 13, TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center };
    private readonly Button _idleConnectBtn = new() { Padding = new Thickness(18, 10), CornerRadius = new CornerRadius(9), HorizontalAlignment = HorizontalAlignment.Center, FontWeight = FontWeight.Bold };
    private readonly Button _toggleDrawerBtn = new() { Padding = new Thickness(12, 7), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 8, 4), Focusable = false };
    private readonly Button _toggleAccessBtn = new() { Padding = new Thickness(12, 7), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 8, 4), Focusable = false };
    private readonly Button _snapshotBtn = new() { Padding = new Thickness(12, 7), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 8, 4), Focusable = false };
    private readonly Button _disconnectBtn = new() { Padding = new Thickness(14, 7), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 0, 4), Focusable = false };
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

    public LiveSessionStagePanel(ActiveSessionController controller, Action? onRequestConnectTab = null)
    {
        ArgumentNullException.ThrowIfNull(controller);
        (_controller, _onRequestConnectTab, _sideDrawer) = (controller, onRequestConnectTab, new SessionSideDrawer(controller));
        (_idleIcon, _screenImage) = (VectorIconFactory.Create(LucideIconKind.Monitor, 34, Brushes.White), new Image { Source = _canvasRenderer.Bitmap, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        _telemetryBadge.Child = _telemetryText;
        (CornerRadius, Padding, BorderThickness, HorizontalAlignment, VerticalAlignment) = (new CornerRadius(16), new Thickness(18, 16), new Thickness(1), HorizontalAlignment.Stretch, VerticalAlignment.Stretch);
        _frameTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(28) };
        _frameTimer.Tick += async (_, _) => await RenderNextFrameAsync().ConfigureAwait(true);
        WireStageActions();
        BuildStageHierarchy();
    }

    public static (int X, int Y) MapPointToCanvas((double X, double Y) pt, (double Width, double Height) bounds)
    {
        var (bw, bh) = (Math.Max(1.0, bounds.Width), Math.Max(1.0, bounds.Height));
        var scale = Math.Min(bw / LiveFrameCanvasRenderer.Width, bh / LiveFrameCanvasRenderer.Height);
        var (drawW, drawH) = (Math.Max(1.0, LiveFrameCanvasRenderer.Width * scale), Math.Max(1.0, LiveFrameCanvasRenderer.Height * scale));
        return ((int)Math.Clamp((pt.X - ((bw - drawW) * 0.5)) / drawW * LiveFrameCanvasRenderer.Width, 0, LiveFrameCanvasRenderer.Width - 1),
                (int)Math.Clamp((pt.Y - ((bh - drawH) * 0.5)) / drawH * LiveFrameCanvasRenderer.Height, 0, LiveFrameCanvasRenderer.Height - 1));
    }

    public void ApplyResponsiveLayout(double availableWidth) { _availableWidth = availableWidth; UpdateHeaderLayout(); UpdateBodyLayout(); }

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
        if (active && IsVisible && !_state.DrawerOpen) { Dispatcher.UIThread.Post(() => _ = _screenViewport.Focus(), DispatcherPriority.Input); }
        ApplyLocalization(localizer);
        ApplyTheme(theme);
    }

    public void ApplyLocalization(ILocalizer localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        (_localizer, _idleTitle.Text, _idleDesc.Text, _idleConnectBtn.Content) = (localizer, localizer[CommonKeys.LiveStageIdleTitle], localizer[CommonKeys.LiveStageIdleDesc], localizer[CommonKeys.NavConnect]);
        (_toggleDrawerBtn.Content, _toggleAccessBtn.Content, _snapshotBtn.Content, _disconnectBtn.Content) = (localizer[CommonKeys.LiveToggleDrawer], localizer[CommonKeys.LiveToggleControl], localizer[CommonKeys.LiveCaptureSnapshot], localizer[CommonKeys.ActionDisconnect]);
        _sideDrawer.ApplyLocalization(localizer);
        UpdateActiveTexts(localizer);
    }

    public void ApplyTheme(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        (_theme, Background, BorderBrush) = (theme, ThemeBrushMap.Resolve(theme, ThemeToken.Surface), ThemeBrushMap.Resolve(theme, _controller.ActiveSession is not null ? ThemeToken.Primary : ThemeToken.Border));
        StyleIdleAndViewport(theme);
        StyleToolbarAndButtons(theme);
        _sideDrawer.ApplyTheme(theme);
    }

    private void WireStageActions()
    {
        _screenViewport.Cursor = new Cursor(StandardCursorType.Arrow);
        _idleConnectBtn.Click += (_, _) => _onRequestConnectTab?.Invoke();
        _toggleDrawerBtn.Click += (_, _) => { _state.DrawerOpen = !_state.DrawerOpen; if (_localizer is not null && _theme is not null) { RefreshStage(_localizer, _theme); } };
        _toggleAccessBtn.Click += async (_, _) => { _state.Mode = 0; await _controller.ToggleActiveAccessLevelAsync(CancellationToken.None).ConfigureAwait(true); _ = _screenViewport.Focus(); };
        _snapshotBtn.Click += async (_, _) => { await _controller.CaptureSnapshotAsync(CancellationToken.None).ConfigureAwait(true); _state.Mode = 2; if (_localizer is not null) { UpdateActiveTexts(_localizer); } _ = _screenViewport.Focus(); };
        _disconnectBtn.Click += async (_, _) => await _controller.DisconnectActiveAsync(CancellationToken.None).ConfigureAwait(true);
        _screenViewport.PointerPressed += OnViewportPointerPressed;
        _screenViewport.PointerMoved += OnViewportPointerMoved;
        _screenViewport.PointerReleased += OnViewportPointerReleased;
        _screenViewport.PointerWheelChanged += (_, e) => { e.Handled = true; _ = _controller.TryInjectPointer(MapPointerToLiveCoords(e), InputActionKind.MouseWheel, (int)(e.Delta.Y * 120)); ScheduleFollowUpFrame(); };
        _screenViewport.KeyDown += OnViewportKeyDown;
        _screenViewport.KeyUp += (_, e) => { if (!AvaloniaKeyMapper.ShouldDeferToTextInput(e.Key, e.KeyModifiers, e.KeySymbol)) { _ = _controller.TryInjectKey(AvaloniaKeyMapper.ToVirtualKey(e.Key), isKeyDown: false, (0, e.KeyModifiers.HasFlag(KeyModifiers.Shift), AvaloniaKeyMapper.IsCtrlShortcut(e.KeyModifiers))); e.Handled = true; } };
        _screenViewport.TextInput += OnViewportTextInput;
    }

    private void BuildStageHierarchy()
    {
        _idleCard.Child = new StackPanel { Spacing = 14, HorizontalAlignment = HorizontalAlignment.Center, Children = { _idleIcon, _idleTitle, _idleDesc, _idleConnectBtn } };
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
        PlaceCell(_headerLeftWrap, 0, 0);
        PlaceCell(_headerActionsWrap, stack ? 0 : 1, stack ? 1 : 0);
    }

    private void UpdateBodyLayout()
    {
        var stack = _availableWidth < 740;
        _sideDrawer.SetStackedMode(stack);
        var (showDrawer, beside) = (_state.DrawerOpen && _sideDrawer.IsVisible, !stack && _state.DrawerOpen && _sideDrawer.IsVisible);
        (_bodyGrid.ColumnDefinitions, _bodyGrid.RowDefinitions) = (new ColumnDefinitions(beside ? "*,Auto" : "*"), new RowDefinitions(stack && showDrawer ? "*,Auto" : "*"));
        PlaceCell(_screenViewport, 0, 0);
        PlaceCell(_sideDrawer, beside ? 1 : 0, stack && showDrawer ? 1 : 0);
    }

    private static void PlaceCell(Control control, int col, int row) { Grid.SetColumn(control, col); Grid.SetRow(control, row); }

    private void UpdateActiveTexts(ILocalizer localizer)
    {
        var peerName = _controller.ActiveSession?.Peer.Name.Value ?? localizer[CommonKeys.AppTitle];
        _stageTitle.Text = localizer.Format(CommonKeys.LiveStageTitle, new Dictionary<string, object?>(StringComparer.Ordinal) { ["peer"] = peerName });
        var snap = _controller.GetTelemetrySnapshot();
        _telemetryText.Text = localizer.Format(CommonKeys.LiveTelemetryFormat, new Dictionary<string, object?>(StringComparer.Ordinal) { ["fps"] = snap.Fps, ["kb"] = snap.KilobytesPerSecond });
        UpdateFeedbackLabel(localizer);
    }

    private void UpdateFeedbackLabel(ILocalizer localizer) { _inputFeedbackText.Text = FormatFeedbackText(localizer); if (_theme is not null) { UpdateFeedbackForeground(_theme); } }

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
        (_idleCard.Background, _idleCard.BorderBrush, _idleIcon.Foreground) = (ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated), ThemeBrushMap.Resolve(theme, ThemeToken.Border), ThemeBrushMap.Resolve(theme, ThemeToken.Primary));
        (_idleTitle.Foreground, _idleDesc.Foreground, _idleConnectBtn.Background, _idleConnectBtn.Foreground) = (ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary), ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary), ThemeBrushMap.Resolve(theme, ThemeToken.Primary), ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary));
        (_screenViewport.Background, _screenViewport.BorderBrush) = (ThemeBrushMap.Resolve(theme, ThemeToken.Background), ThemeBrushMap.Resolve(theme, ThemeToken.Primary));
    }

    private void StyleToolbarAndButtons(ThemeDefinition theme)
    {
        (_stageTitle.Foreground, _telemetryBadge.Background, _telemetryText.Foreground) = (ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary), ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle), ThemeBrushMap.Resolve(theme, ThemeToken.Primary));
        UpdateFeedbackForeground(theme);
        (_toggleDrawerBtn.Background, _toggleDrawerBtn.Foreground) = (ThemeBrushMap.Resolve(theme, _state.DrawerOpen ? ThemeToken.PrimarySubtle : ThemeToken.SurfaceElevated), ThemeBrushMap.Resolve(theme, _state.DrawerOpen ? ThemeToken.Primary : ThemeToken.TextPrimary));
        (_toggleAccessBtn.Background, _toggleAccessBtn.Foreground, _snapshotBtn.Background, _snapshotBtn.Foreground) = (ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated), ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary), ThemeBrushMap.Resolve(theme, ThemeToken.Primary), ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary));
        (_disconnectBtn.Background, _disconnectBtn.Foreground) = (ThemeBrushMap.Resolve(theme, ThemeToken.Danger), ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary));
    }

    private void UpdateFeedbackForeground(ThemeDefinition theme) =>
        _inputFeedbackText.Foreground = ThemeBrushMap.Resolve(theme, _state.Mode == 2 || _controller.GetActiveAccessLevel() == RemoteDesk.Domain.SessionAccessLevel.FullControl ? ThemeToken.Success : ThemeToken.Warning);

    private void SyncTimer(bool shouldRun)
    {
        _frameTimer.Interval = TimeSpan.FromMilliseconds(_controller.GetFrameIntervalMilliseconds());
        if (shouldRun && !_frameTimer.IsEnabled) { _frameTimer.Start(); _ = RenderNextFrameAsync(); } else if (!shouldRun && _frameTimer.IsEnabled) { _frameTimer.Stop(); }
    }

    private async Task RenderNextFrameAsync()
    {
        if (_state.Rendering || _controller.ActiveSession is null) { return; }
        _state.Rendering = true;
        try
        {
            using var lease = await _controller.CaptureLiveFrameAsync(CancellationToken.None).ConfigureAwait(true);
            _canvasRenderer.UpdateFrame(lease.Memory.Span, _controller.LastCursorPosition, (_state.Dragging && !_controller.IsWindowDragActive, _dragStart.X, _dragStart.Y, _state.Pressed));
            if (_localizer is not null) { UpdateActiveTexts(_localizer); }
            _screenImage.InvalidateVisual();
        }
        finally { _state.Rendering = false; }
    }

    private void OnViewportPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        _ = _screenViewport.Focus();
        e.Handled = true;
        e.Pointer.Capture(_screenViewport);
        var (pos, props) = (MapPointerToLiveCoords(e), e.GetCurrentPoint(_screenImage).Properties);
        var kind = props.IsRightButtonPressed ? InputActionKind.RightButtonDown : (e.ClickCount >= 2 ? InputActionKind.LeftDoubleClick : InputActionKind.LeftButtonDown);
        (_state.Pressed, _state.Dragging, _dragStart, _state.Mode) = (true, false, pos, 3);
        DispatchPointerAndRedraw(pos, kind, forceFrameCapture: true);
    }

    private void OnViewportPointerMoved(object? sender, PointerEventArgs e)
    {
        var (pos, props) = (MapPointerToLiveCoords(e), e.GetCurrentPoint(_screenImage).Properties);
        (_state.Pressed, _state.Dragging) = (props.IsLeftButtonPressed || props.IsRightButtonPressed, props.IsLeftButtonPressed);
        if (_state.Dragging) { _state.Mode = 4; }
        var shouldCapture = _state.Dragging && Environment.TickCount64 - _lastDragCaptureTick >= 20;
        if (shouldCapture) { _lastDragCaptureTick = Environment.TickCount64; }
        DispatchPointerAndRedraw(pos, _state.Dragging ? InputActionKind.LeftButtonDrag : InputActionKind.PointerMove, shouldCapture);
    }

    private void OnViewportPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        e.Pointer.Capture(null);
        e.Handled = true;
        var kind = e.InitialPressMouseButton == MouseButton.Right ? InputActionKind.RightButtonUp : InputActionKind.LeftButtonUp;
        (_state.Pressed, _state.Dragging, _state.Mode) = (false, false, 3);
        DispatchPointerAndRedraw(MapPointerToLiveCoords(e), kind, forceFrameCapture: true);
    }

    private void OnViewportKeyDown(object? sender, KeyEventArgs e)
    {
        if (AvaloniaKeyMapper.ShouldDeferToTextInput(e.Key, e.KeyModifiers, e.KeySymbol)) { return; }
        var (vk, ctrl) = (AvaloniaKeyMapper.ToVirtualKey(e.Key), AvaloniaKeyMapper.IsCtrlShortcut(e.KeyModifiers));
        if (vk > 0) { _ = _controller.TryInjectKey(vk, isKeyDown: true, (0, e.KeyModifiers.HasFlag(KeyModifiers.Shift), ctrl)); }
        (_lastKeyName, _state.Mode, e.Handled) = (e.Key.ToString(), 1, e.Key != Key.None);
        if (_localizer is not null) { UpdateFeedbackLabel(_localizer); }
        ScheduleFollowUpFrame();
    }

    private void OnViewportTextInput(object? sender, TextInputEventArgs e)
    {
        if (string.IsNullOrEmpty(e.Text) || !e.Text.Any(AvaloniaKeyMapper.IsTextInputChar)) { return; }
        foreach (var ch in e.Text.Where(AvaloniaKeyMapper.IsTextInputChar)) { _ = _controller.TryInjectKey(0, isKeyDown: true, (ch, false, false)); }
        (_lastKeyName, _state.Mode, e.Handled) = (e.Text, 1, true);
        if (_localizer is not null) { UpdateFeedbackLabel(_localizer); }
        ScheduleFollowUpFrame();
    }

    private void DispatchPointerAndRedraw((int X, int Y) pos, InputActionKind kind, bool forceFrameCapture)
    {
        _ = _controller.TryInjectPointer(pos, kind);
        _canvasRenderer.RedrawOverlay(_controller.LastCursorPosition, (_state.Dragging && !_controller.IsWindowDragActive, _dragStart.X, _dragStart.Y, _state.Pressed));
        if (_localizer is not null && kind != InputActionKind.PointerMove) { UpdateFeedbackLabel(_localizer); }
        _screenImage.InvalidateVisual();
        if (forceFrameCapture) { ScheduleFollowUpFrame(); }
    }

    private async void ScheduleFollowUpFrame()
    {
        await Task.Delay(12).ConfigureAwait(true);
        await RenderNextFrameAsync().ConfigureAwait(true);
        await Task.Delay(32).ConfigureAwait(true);
        await RenderNextFrameAsync().ConfigureAwait(true);
    }

    private (int X, int Y) MapPointerToLiveCoords(PointerEventArgs e)
    {
        var target = _screenImage.Bounds.Width > 1 && _screenImage.Bounds.Height > 1 ? (Visual)_screenImage : _screenViewport;
        var pt = e.GetPosition(target);
        return MapPointToCanvas((pt.X, pt.Y), (target.Bounds.Width, target.Bounds.Height));
    }
}

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using RemoteDesk.Desktop.Controls;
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
    private readonly LiveSessionFloatingBar _floatingBar;
    private readonly LiveSessionActionMenu _actionMenu;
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
    private readonly Button _toggleDrawerBtn = new() { Padding = new Thickness(10, 6), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 6, 4), Focusable = false };
    private readonly Button _toggleAccessBtn = new() { Padding = new Thickness(10, 6), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 6, 4), Focusable = false };
    private readonly Button _snapshotBtn = new() { Padding = new Thickness(10, 6), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 6, 4), Focusable = false };
    private readonly Button _disconnectBtn = new() { Padding = new Thickness(12, 6), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 0, 4), Focusable = false };
    private readonly Button _toggleFullscreenBtn = new() { Padding = new Thickness(10, 6), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 6, 4), Focusable = false };
    private readonly PathIcon _fullscreenIcon;
    private readonly PathIcon _minimizeIcon;
    private readonly Image _screenImage;
    private readonly PathIcon _idleIcon;
    private readonly LiveStagePointerCoordinator _pointerCoordinator;
    private RemoteDesk.Domain.SessionId? _lastSessionId;
    private ILocalizer? _localizer;
    private ThemeDefinition? _theme;
    private double _availableWidth = 960;
    private bool _drawerOpen;
    private bool _isRendering;
    private int _feedbackMode;
    private string _feedbackKey = string.Empty;
    private bool _isFullScreen;

    public Action? OnToggleFullScreen { get; set; }

    public LiveSessionStagePanel(ActiveSessionController controller, Action? onRequestConnectTab = null)
    {
        ArgumentNullException.ThrowIfNull(controller);
        (_controller, _onRequestConnectTab, _sideDrawer) = (controller, onRequestConnectTab, new SessionSideDrawer(controller));
        _actionMenu = new LiveSessionActionMenu(controller, act => OnInputFeedback(5, act));
        (_idleIcon, _screenImage) = (VectorIconFactory.Create(LucideIconKind.Monitor, 34, Brushes.White), new Image { Source = _canvasRenderer.Bitmap, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        _fullscreenIcon = VectorIconFactory.Create(LucideIconKind.Maximize, 14, Brushes.White);
        _minimizeIcon = VectorIconFactory.Create(LucideIconKind.Minimize, 14, Brushes.White);
        _floatingBar = new LiveSessionFloatingBar(
            () => OnToggleFullScreen?.Invoke(),
            ToggleAccessAsync,
            ToggleDrawer,
            DisconnectAsync,
            () => _ = _controller.ExecuteSpecialActionAsync(SpecialKeyAction.CtrlAltDel, CancellationToken.None),
            () => _controller.ToggleScaleMode());
        _pointerCoordinator = new LiveStagePointerCoordinator(controller, _canvasRenderer, _screenViewport, _screenImage, RenderNextFrameAsync, OnInputFeedback, () => OnToggleFullScreen?.Invoke(), () => _isFullScreen);
        _telemetryBadge.Child = _telemetryText;
        (CornerRadius, Padding, BorderThickness, HorizontalAlignment, VerticalAlignment, ClipToBounds) = (new CornerRadius(16), new Thickness(18, 16), new Thickness(1), HorizontalAlignment.Stretch, VerticalAlignment.Stretch, true);
        _frameTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(28) };
        _frameTimer.Tick += async (_, _) => await RenderNextFrameAsync().ConfigureAwait(true);
        WireStageActions();
        BuildStageHierarchy();
    }

    public static (int X, int Y) MapPointToCanvas((double X, double Y) pt, (double Width, double Height) bounds) =>
        MapPointToCanvas(pt, bounds, (LiveFrameCanvasRenderer.Width, LiveFrameCanvasRenderer.Height));

    public static (int X, int Y) MapPointToCanvas((double X, double Y) pt, (double Width, double Height) bounds, (int Width, int Height) canvasSize)
    {
        var (cw, ch) = (Math.Max(1, canvasSize.Width), Math.Max(1, canvasSize.Height));
        var (bw, bh) = (Math.Max(1.0, bounds.Width), Math.Max(1.0, bounds.Height));
        var scale = Math.Min(bw / cw, bh / ch);
        var (drawW, drawH) = (Math.Max(1.0, cw * scale), Math.Max(1.0, ch * scale));
        return ((int)Math.Clamp((pt.X - ((bw - drawW) * 0.5)) / drawW * cw, 0, cw - 1),
                (int)Math.Clamp((pt.Y - ((bh - drawH) * 0.5)) / drawH * ch, 0, ch - 1));
    }

    public void ApplyResponsiveLayout(double availableWidth) { _availableWidth = availableWidth; UpdateHeaderLayout(); UpdateBodyLayout(); }

    public void RefreshStage(ILocalizer localizer, ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        ArgumentNullException.ThrowIfNull(theme);
        (_localizer, _theme) = (localizer, theme);
        if (_controller.ActiveSession?.Id != _lastSessionId) { _lastSessionId = _controller.ActiveSession?.Id; _feedbackMode = 0; }
        var active = _controller.ActiveSession is not null;
        (_idleCard.IsVisible, _activeStageGrid.IsVisible) = (!active, active);
        RenderOptions.SetBitmapInterpolationMode(_screenImage, BitmapInterpolationMode.HighQuality);
        _actionMenu.ApplyLocalization(localizer);
        _actionMenu.ApplyTheme(theme);
        _sideDrawer.RefreshDrawer(localizer, theme);
        _sideDrawer.IsVisible = _drawerOpen && _sideDrawer.IsVisible;
        _floatingBar.RefreshTheme(theme, localizer, _isFullScreen);
        ApplyResponsiveLayout(_availableWidth);
        SyncTimer(active);
        if (active && IsVisible && !_drawerOpen) { Dispatcher.UIThread.Post(() => _ = _screenViewport.Focus(), DispatcherPriority.Input); }
        ApplyLocalization(localizer);
        ApplyTheme(theme);
    }

    public void SetFullScreenMode(bool isFullScreen)
    {
        _isFullScreen = isFullScreen;
        (_headerGrid.IsVisible, _floatingBar.IsVisible) = (!isFullScreen, isFullScreen);
        Margin = isFullScreen ? new Thickness(0) : new Thickness(16, 14);
        Padding = isFullScreen ? new Thickness(0) : new Thickness(18, 16);
        BorderThickness = new Thickness(isFullScreen ? 0 : 1);
        _screenViewport.CornerRadius = new CornerRadius(isFullScreen ? 0 : 12);
        _screenViewport.BorderThickness = new Thickness(isFullScreen ? 0 : 1.5);
        _screenViewport.Padding = new Thickness(isFullScreen ? 0 : 4);
        if (_localizer is not null && _theme is not null) { RefreshStage(_localizer, _theme); }
    }

    public void ApplyLocalization(ILocalizer localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        (_localizer, _idleTitle.Text, _idleDesc.Text, _idleConnectBtn.Content) = (localizer, localizer[CommonKeys.LiveStageIdleTitle], localizer[CommonKeys.LiveStageIdleDesc], localizer[CommonKeys.NavConnect]);
        (_toggleDrawerBtn.Content, _toggleAccessBtn.Content, _snapshotBtn.Content, _disconnectBtn.Content) = (localizer[CommonKeys.LiveToggleDrawer], localizer[CommonKeys.LiveToggleControl], localizer[CommonKeys.LiveCaptureSnapshot], localizer[CommonKeys.ActionDisconnect]);
        var fsKey = _isFullScreen ? CommonKeys.LiveExitFullScreen : CommonKeys.LiveFullScreen;
        ToolTip.SetTip(_toggleFullscreenBtn, localizer[fsKey]);
        AutomationProperties.SetName(_toggleFullscreenBtn, localizer[fsKey]);
        _actionMenu.ApplyLocalization(localizer);
        _sideDrawer.ApplyLocalization(localizer);
        UpdateActiveTexts(localizer);
    }

    public void ApplyTheme(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        (_theme, Background, BorderBrush) = (theme, ThemeBrushMap.Resolve(theme, ThemeToken.Surface), ThemeBrushMap.Resolve(theme, _controller.ActiveSession is not null ? ThemeToken.Primary : ThemeToken.Border));
        StyleIdleAndViewport(theme);
        StyleToolbarAndButtons(theme);
        _actionMenu.ApplyTheme(theme);
        _sideDrawer.ApplyTheme(theme);
    }

    private void WireStageActions()
    {
        _idleConnectBtn.Click += (_, _) => _onRequestConnectTab?.Invoke();
        _toggleDrawerBtn.Click += (_, _) => ToggleDrawer();
        _toggleAccessBtn.Click += (_, _) => ToggleAccessAsync();
        _snapshotBtn.Click += async (_, _) => { await _controller.CaptureSnapshotAsync(CancellationToken.None).ConfigureAwait(true); _feedbackMode = 2; if (_localizer is not null) { UpdateActiveTexts(_localizer); } _ = _screenViewport.Focus(); };
        _disconnectBtn.Click += (_, _) => DisconnectAsync();
        _toggleFullscreenBtn.Click += (_, _) => OnToggleFullScreen?.Invoke();
    }

    private void ToggleDrawer() { _drawerOpen = !_drawerOpen; if (_localizer is not null && _theme is not null) { RefreshStage(_localizer, _theme); } }
    private async void ToggleAccessAsync() { _feedbackMode = 0; await _controller.ToggleActiveAccessLevelAsync(CancellationToken.None).ConfigureAwait(true); _ = _screenViewport.Focus(); }
    private async void DisconnectAsync() => await _controller.DisconnectActiveAsync(CancellationToken.None).ConfigureAwait(true);

    private void BuildStageHierarchy()
    {
        _idleCard.Child = new StackPanel { Spacing = 14, HorizontalAlignment = HorizontalAlignment.Center, Children = { _idleIcon, _idleTitle, _idleDesc, _idleConnectBtn } };
        _screenViewport.Child = _screenImage;
        _bodyGrid.Children.AddRange([_screenViewport, _sideDrawer]);
        _headerLeftWrap.Children.AddRange([_stageTitle, _telemetryBadge, _inputFeedbackText]);
        _headerActionsWrap.Children.AddRange([_actionMenu, _toggleDrawerBtn, _toggleAccessBtn, _snapshotBtn, _toggleFullscreenBtn, _disconnectBtn]);
        _headerGrid.Children.AddRange([_headerLeftWrap, _headerActionsWrap]);
        ApplyResponsiveLayout(_availableWidth);
        Grid.SetRow(_headerGrid, 0);
        Grid.SetRow(_bodyGrid, 1);
        _activeStageGrid.Children.AddRange([_headerGrid, _bodyGrid]);
        Child = new Grid { Children = { _idleCard, _activeStageGrid, _floatingBar } };
    }

    private void UpdateHeaderLayout()
    {
        var stack = _availableWidth < 1180;
        (_headerGrid.ColumnDefinitions, _headerGrid.RowDefinitions) = (new ColumnDefinitions(stack ? "*" : "*,Auto"), new RowDefinitions(stack ? "Auto,Auto" : "Auto"));
        Grid.SetColumn(_headerLeftWrap, 0);
        Grid.SetRow(_headerLeftWrap, 0);
        Grid.SetColumn(_headerActionsWrap, stack ? 0 : 1);
        Grid.SetRow(_headerActionsWrap, stack ? 1 : 0);
        _headerActionsWrap.Margin = stack ? new Thickness(0, 4, 0, 0) : new Thickness(0);
    }

    private void UpdateBodyLayout()
    {
        var stack = _availableWidth < 880;
        _sideDrawer.SetStackedMode(stack);
        var (showDrawer, beside) = (_drawerOpen && _sideDrawer.IsVisible, !stack && _drawerOpen && _sideDrawer.IsVisible);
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
        var resText = snap.ResolutionWidth > 0 ? $"{snap.ResolutionWidth}x{snap.ResolutionHeight}" : "HD";
        var telemetry = $"{snap.Fps} FPS • {snap.KilobytesPerSecond} KB/s • {resText}";
        _telemetryText.Text = telemetry;
        _floatingBar.UpdateInfo(peerName, telemetry, _toggleAccessBtn.Content?.ToString() ?? string.Empty);
        UpdateFeedbackLabel(localizer);
    }

    private void OnInputFeedback(int mode, string key) { _feedbackMode = mode; _feedbackKey = key; if (_localizer is not null) { UpdateFeedbackLabel(_localizer); } }

    private void UpdateFeedbackLabel(ILocalizer localizer) { _inputFeedbackText.Text = FormatFeedbackText(localizer); if (_theme is not null) { UpdateFeedbackForeground(_theme); } }

    private string FormatFeedbackText(ILocalizer localizer)
    {
        if (_feedbackMode == 5) { return localizer.Format(CommonKeys.LiveSpecialInjected, new Dictionary<string, object?>(StringComparer.Ordinal) { ["action"] = _feedbackKey }); }
        if (_feedbackMode == 2) { return localizer[CommonKeys.LiveSnapshotSaved]; }
        if (_controller.GetActiveAccessLevel() != RemoteDesk.Domain.SessionAccessLevel.FullControl) { return localizer[CommonKeys.LiveInputBlocked]; }
        if (_feedbackMode == 1) { return localizer.Format(CommonKeys.LiveKeyInjected, new Dictionary<string, object?>(StringComparer.Ordinal) { ["key"] = _feedbackKey }); }
        var (cx, cy) = _controller.LastCursorPosition;
        var key = _feedbackMode == 4 ? CommonKeys.LivePointerDrag : (_feedbackMode == 3 ? CommonKeys.LivePointerClick : CommonKeys.LiveInputGranted);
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
        (_toggleDrawerBtn.Background, _toggleDrawerBtn.Foreground) = (ThemeBrushMap.Resolve(theme, _drawerOpen ? ThemeToken.PrimarySubtle : ThemeToken.SurfaceElevated), ThemeBrushMap.Resolve(theme, _drawerOpen ? ThemeToken.Primary : ThemeToken.TextPrimary));
        (_toggleAccessBtn.Background, _toggleAccessBtn.Foreground, _snapshotBtn.Background, _snapshotBtn.Foreground) = (ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated), ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary), ThemeBrushMap.Resolve(theme, ThemeToken.Primary), ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary));
        _toggleFullscreenBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated);
        _toggleFullscreenBtn.Content = _isFullScreen ? _minimizeIcon : _fullscreenIcon;
        _fullscreenIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _minimizeIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        (_disconnectBtn.Background, _disconnectBtn.Foreground) = (ThemeBrushMap.Resolve(theme, ThemeToken.Danger), ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary));
    }

    private void UpdateFeedbackForeground(ThemeDefinition theme) =>
        _inputFeedbackText.Foreground = ThemeBrushMap.Resolve(theme, _feedbackMode == 2 || _controller.GetActiveAccessLevel() == RemoteDesk.Domain.SessionAccessLevel.FullControl ? ThemeToken.Success : ThemeToken.Warning);

    private void SyncTimer(bool shouldRun)
    {
        _frameTimer.Interval = TimeSpan.FromMilliseconds(_controller.GetFrameIntervalMilliseconds());
        if (shouldRun && !_frameTimer.IsEnabled) { _frameTimer.Start(); _ = RenderNextFrameAsync(); } else if (!shouldRun && _frameTimer.IsEnabled) { _frameTimer.Stop(); }
    }

    private async Task RenderNextFrameAsync()
    {
        if (_isRendering || _controller.ActiveSession is null) { return; }
        _isRendering = true;
        try
        {
            using var lease = await _controller.CaptureLiveFrameAsync(CancellationToken.None).ConfigureAwait(true);
            var geom = _controller.GetCurrentLiveGeometry();
            _canvasRenderer.UpdateFrame(lease.Memory.Span, geom, _controller.LastCursorPosition, _pointerCoordinator.DragOverlayState, _controller.LastRemoteCursor);
            if (_screenImage.Source != _canvasRenderer.Bitmap)
            {
                _screenImage.Source = _canvasRenderer.Bitmap;
            }

            _screenImage.Stretch = _controller.IsOriginalScaleEnabled ? Stretch.None : Stretch.Uniform;
            if (_localizer is not null) { UpdateActiveTexts(_localizer); }
            _screenImage.InvalidateVisual();
        }
        finally { _isRendering = false; }
    }
}

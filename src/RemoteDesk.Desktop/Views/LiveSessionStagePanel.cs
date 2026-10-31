using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Views;

internal sealed class LiveSessionStagePanel : Border
{
    private readonly ActiveSessionController _controller;
    private readonly SessionSideDrawer _sideDrawer;
    private readonly WriteableBitmap _canvasBitmap = FrameBitmapRenderer.CreateBlankBitmap();
    private readonly DispatcherTimer _frameTimer;
    private readonly Border _idleCard = new() { CornerRadius = new CornerRadius(12), Padding = new Thickness(28), BorderThickness = new Thickness(1) };
    private readonly Grid _activeStageGrid = new() { RowDefinitions = new RowDefinitions("Auto,*"), RowSpacing = 14, IsVisible = false };
    private readonly Grid _bodyGrid = new() { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 18, RowSpacing = 14 };
    private readonly Border _screenViewport = new() { CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1.5), Padding = new Thickness(8), MinHeight = 290 };
    private readonly Border _telemetryBadge = new() { CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 5), VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _stageTitle = new() { FontSize = 18, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _telemetryText = new() { FontSize = 12, FontWeight = FontWeight.SemiBold };
    private readonly TextBlock _inputFeedbackText = new() { FontSize = 12.5, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _idleTitle = new() { FontSize = 17, FontWeight = FontWeight.Bold, HorizontalAlignment = HorizontalAlignment.Center, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _idleDesc = new() { FontSize = 13, TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Button _toggleAccessBtn = new() { Padding = new Thickness(12, 7), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 8, 4) };
    private readonly Button _snapshotBtn = new() { Padding = new Thickness(12, 7), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 8, 4) };
    private readonly Button _disconnectBtn = new() { Padding = new Thickness(14, 7), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 0, 4) };
    private readonly Image _screenImage;
    private readonly PathIcon _idleIcon;
    private ILocalizer? _localizer;
    private ThemeDefinition? _theme;
    private double _availableWidth = 960;

    public LiveSessionStagePanel(ActiveSessionController controller)
    {
        ArgumentNullException.ThrowIfNull(controller);
        _controller = controller;
        _sideDrawer = new SessionSideDrawer(controller);
        _idleIcon = VectorIconFactory.Create(LucideIconKind.Monitor, 32, Brushes.White);
        _screenImage = new Image { Source = _canvasBitmap, Stretch = Stretch.Uniform };
        _telemetryBadge.Child = _telemetryText;
        CornerRadius = new CornerRadius(16);
        Padding = new Thickness(24);
        BorderThickness = new Thickness(1);
        _frameTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(85) };
        _frameTimer.Tick += async (_, _) => await RenderNextFrameAsync().ConfigureAwait(true);
        WireStageActions();
        BuildStageHierarchy();
    }

    public void ApplyResponsiveLayout(double availableWidth)
    {
        _availableWidth = availableWidth;
        UpdateBodyLayout();
    }

    public void RefreshStage(ILocalizer localizer, ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        ArgumentNullException.ThrowIfNull(theme);
        _localizer = localizer;
        _theme = theme;
        var active = _controller.ActiveSession;
        _idleCard.IsVisible = active is null;
        _activeStageGrid.IsVisible = active is not null;
        _sideDrawer.RefreshDrawer(localizer, theme);
        UpdateBodyLayout();
        SyncTimer(active is not null);
        ApplyLocalization(localizer);
        ApplyTheme(theme);
    }

    public void ApplyLocalization(ILocalizer localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        _localizer = localizer;
        _idleTitle.Text = localizer[CommonKeys.LiveStageIdleTitle];
        _idleDesc.Text = localizer[CommonKeys.LiveStageIdleDesc];
        _toggleAccessBtn.Content = localizer[CommonKeys.LiveToggleControl];
        _snapshotBtn.Content = localizer[CommonKeys.LiveCaptureSnapshot];
        _disconnectBtn.Content = localizer[CommonKeys.ActionDisconnect];
        _sideDrawer.ApplyLocalization(localizer);
        UpdateActiveTexts(localizer);
    }

    public void ApplyTheme(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        _theme = theme;
        Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        BorderBrush = ThemeBrushMap.Resolve(theme, _controller.ActiveSession is not null ? ThemeToken.Primary : ThemeToken.Border);
        StyleIdleAndViewport(theme);
        StyleToolbarAndButtons(theme);
        _sideDrawer.ApplyTheme(theme);
    }

    private void WireStageActions()
    {
        _screenViewport.Focusable = true;
        _toggleAccessBtn.Click += async (_, _) =>
            await _controller.ToggleActiveAccessLevelAsync(CancellationToken.None).ConfigureAwait(true);
        _snapshotBtn.Click += async (_, _) => await CaptureManualSnapshotAsync().ConfigureAwait(true);
        _disconnectBtn.Click += async (_, _) => await _controller.DisconnectActiveAsync(CancellationToken.None).ConfigureAwait(true);
        _screenViewport.PointerPressed += OnViewportPointerPressed;
        _screenViewport.PointerMoved += OnViewportPointerMoved;
        _screenViewport.KeyDown += OnViewportKeyDown;
    }

    private void BuildStageHierarchy()
    {
        _idleCard.Child = new StackPanel { Spacing = 10, HorizontalAlignment = HorizontalAlignment.Center, Children = { _idleIcon, _idleTitle, _idleDesc } };
        DockPanel.SetDock(_inputFeedbackText, Dock.Bottom);
        _screenViewport.Child = new DockPanel { LastChildFill = true, Children = { _inputFeedbackText, _screenImage } };
        _bodyGrid.Children.Add(_screenViewport);
        _bodyGrid.Children.Add(_sideDrawer);
        UpdateBodyLayout();
        var header = BuildStageHeader();
        Grid.SetRow(header, 0);
        Grid.SetRow(_bodyGrid, 1);
        _activeStageGrid.Children.Add(header);
        _activeStageGrid.Children.Add(_bodyGrid);
        Child = new Grid { Children = { _idleCard, _activeStageGrid } };
    }

    private void UpdateBodyLayout()
    {
        var stackDrawer = _availableWidth < 860;
        _sideDrawer.SetStackedMode(stackDrawer);
        if (!_sideDrawer.IsVisible)
        {
            ConfigureBodyCells("*", "*", false);
            return;
        }

        ConfigureBodyCells(stackDrawer ? "*" : "*,Auto", stackDrawer ? "*,Auto" : "*", !stackDrawer);
    }

    private void ConfigureBodyCells(string cols, string rows, bool drawerBeside)
    {
        _bodyGrid.ColumnDefinitions = new ColumnDefinitions(cols);
        _bodyGrid.RowDefinitions = new RowDefinitions(rows);
        Grid.SetColumn(_screenViewport, 0);
        Grid.SetRow(_screenViewport, 0);
        Grid.SetColumn(_sideDrawer, drawerBeside ? 1 : 0);
        Grid.SetRow(_sideDrawer, !drawerBeside && _sideDrawer.IsVisible ? 1 : 0);
    }

    private StackPanel BuildStageHeader()
    {
        var topRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 12, Children = { _stageTitle, _telemetryBadge } };
        Grid.SetColumn(_stageTitle, 0);
        Grid.SetColumn(_telemetryBadge, 1);
        var actionsRow = new WrapPanel { Orientation = Orientation.Horizontal, Children = { _toggleAccessBtn, _snapshotBtn, _disconnectBtn } };
        return new StackPanel { Spacing = 10, Children = { topRow, actionsRow } };
    }

    private void UpdateActiveTexts(ILocalizer localizer)
    {
        var peerName = _controller.ActiveSession?.Peer.Name.Value ?? "Maview";
        _stageTitle.Text = localizer.Format(CommonKeys.LiveStageTitle, new Dictionary<string, object?>(StringComparer.Ordinal) { ["peer"] = peerName });
        var snap = _controller.GetTelemetrySnapshot();
        var telArgs = new Dictionary<string, object?>(StringComparer.Ordinal) { ["fps"] = snap.Fps, ["kb"] = snap.KilobytesPerSecond };
        _telemetryText.Text = localizer.Format(CommonKeys.LiveTelemetryFormat, telArgs);
    }

    private void StyleIdleAndViewport(ThemeDefinition theme)
    {
        _idleCard.Background = ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated);
        _idleCard.BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Border);
        _idleIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _idleTitle.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _idleDesc.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        _screenViewport.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Background);
        _screenViewport.BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
    }

    private void StyleToolbarAndButtons(ThemeDefinition theme)
    {
        _stageTitle.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _telemetryBadge.Background = ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle);
        _telemetryText.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _inputFeedbackText.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        _toggleAccessBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated);
        _toggleAccessBtn.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _snapshotBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _snapshotBtn.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
        _disconnectBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Danger);
        _disconnectBtn.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
    }

    private void SyncTimer(bool shouldRun)
    {
        _frameTimer.Interval = TimeSpan.FromMilliseconds(_controller.IsHighFpsEnabled ? 28 : 85);
        if (shouldRun && !_frameTimer.IsEnabled)
        {
            _frameTimer.Start();
            _ = RenderNextFrameAsync();
        }
        else if (!shouldRun && _frameTimer.IsEnabled)
        {
            _frameTimer.Stop();
        }
    }

    private async Task RenderNextFrameAsync()
    {
        if (_controller.ActiveSession is null)
        {
            return;
        }

        using var lease = await _controller.CaptureFrameAsync(CancellationToken.None).ConfigureAwait(true);
        FrameBitmapRenderer.CopyFrameWithCursorToBitmap(lease.Memory.Span, _canvasBitmap, _controller.LastCursorPosition);
        if (_localizer is not null)
        {
            UpdateActiveTexts(_localizer);
        }

        _screenImage.InvalidateVisual();
        _screenViewport.InvalidateVisual();
    }

    private async Task CaptureManualSnapshotAsync()
    {
        await _controller.CaptureSnapshotAsync(CancellationToken.None).ConfigureAwait(true);
        if (_localizer is not null)
        {
            _inputFeedbackText.Text = _localizer[CommonKeys.LiveSnapshotSaved];
        }
    }

    private void OnViewportPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        _screenViewport.Focus();
        InjectViewportPointer(e.GetPosition(_screenImage), 1);
    }

    private void OnViewportPointerMoved(object? sender, PointerEventArgs e)
    {
        if (e.GetCurrentPoint(_screenImage).Properties.IsLeftButtonPressed)
        {
            InjectViewportPointer(e.GetPosition(_screenImage), 0);
        }
    }

    private void OnViewportKeyDown(object? sender, KeyEventArgs e)
    {
        if (_localizer is null || _theme is null)
        {
            return;
        }

        var (cx, cy) = _controller.LastCursorPosition;
        var granted = _controller.TryInjectInput(cx, cy, (int)e.Key);
        var args = new Dictionary<string, object?>(StringComparer.Ordinal) { ["key"] = e.Key.ToString() };
        _inputFeedbackText.Text = granted ? _localizer.Format(CommonKeys.LiveKeyInjected, args) : _localizer[CommonKeys.LiveInputBlocked];
        _inputFeedbackText.Foreground = ThemeBrushMap.Resolve(_theme, granted ? ThemeToken.Success : ThemeToken.Warning);
    }

    private void InjectViewportPointer(Point pt, int buttonsMask)
    {
        if (_localizer is null || _theme is null)
        {
            return;
        }

        var bounds = _screenImage.Bounds.Width > 1 ? _screenImage.Bounds : _screenViewport.Bounds;
        var remoteX = bounds.Width > 1 ? (int)Math.Clamp(pt.X / bounds.Width * 320, 0, 319) : (int)pt.X;
        var remoteY = bounds.Height > 1 ? (int)Math.Clamp(pt.Y / bounds.Height * 180, 0, 179) : (int)pt.Y;
        var granted = _controller.TryInjectInput(remoteX, remoteY, buttonsMask);
        var args = new Dictionary<string, object?>(StringComparer.Ordinal) { ["x"] = remoteX, ["y"] = remoteY };
        _inputFeedbackText.Text = granted ? _localizer.Format(CommonKeys.LiveInputGranted, args) : _localizer[CommonKeys.LiveInputBlocked];
        _inputFeedbackText.Foreground = ThemeBrushMap.Resolve(_theme, granted ? ThemeToken.Success : ThemeToken.Warning);
        _ = RenderNextFrameAsync();
    }
}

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
    private readonly Border _screenViewport = new() { CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1.5), Padding = new Thickness(8), MinHeight = 290 };
    private readonly Border _telemetryBadge = new() { CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 5), VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _stageTitle = new() { FontSize = 18, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _telemetryText = new() { FontSize = 12, FontWeight = FontWeight.SemiBold };
    private readonly TextBlock _inputFeedbackText = new() { FontSize = 12.5, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _idleTitle = new() { FontSize = 17, FontWeight = FontWeight.Bold, HorizontalAlignment = HorizontalAlignment.Center };
    private readonly TextBlock _idleDesc = new() { FontSize = 13, TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Button _toggleAccessBtn = new() { Padding = new Thickness(12, 7), CornerRadius = new CornerRadius(8) };
    private readonly Button _snapshotBtn = new() { Padding = new Thickness(12, 7), CornerRadius = new CornerRadius(8) };
    private readonly Button _disconnectBtn = new() { Padding = new Thickness(14, 7), CornerRadius = new CornerRadius(8) };
    private readonly Image _screenImage;
    private readonly PathIcon _idleIcon;
    private ILocalizer? _localizer;
    private ThemeDefinition? _theme;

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
        _frameTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) };
        _frameTimer.Tick += async (_, _) => await RenderNextFrameAsync().ConfigureAwait(true);
        WireStageActions();
        BuildStageHierarchy();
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
        _toggleAccessBtn.Click += async (_, _) =>
            await _controller.ToggleActiveAccessLevelAsync(CancellationToken.None).ConfigureAwait(true);
        _snapshotBtn.Click += async (_, _) => await CaptureManualSnapshotAsync().ConfigureAwait(true);
        _disconnectBtn.Click += async (_, _) => await _controller.DisconnectActiveAsync(CancellationToken.None).ConfigureAwait(true);
        _screenViewport.PointerPressed += OnViewportPointerPressed;
    }

    private void BuildStageHierarchy()
    {
        _idleCard.Child = BuildIdleStack();
        _screenViewport.Child = BuildViewportContent();
        var bodyGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 18 };
        Grid.SetColumn(_screenViewport, 0);
        Grid.SetColumn(_sideDrawer, 1);
        bodyGrid.Children.Add(_screenViewport);
        bodyGrid.Children.Add(_sideDrawer);
        var header = BuildStageHeader();
        Grid.SetRow(header, 0);
        Grid.SetRow(bodyGrid, 1);
        _activeStageGrid.Children.Add(header);
        _activeStageGrid.Children.Add(bodyGrid);
        var root = new Grid();
        root.Children.Add(_idleCard);
        root.Children.Add(_activeStageGrid);
        Child = root;
    }

    private StackPanel BuildIdleStack()
    {
        var stack = new StackPanel { Spacing = 10, HorizontalAlignment = HorizontalAlignment.Center };
        stack.Children.Add(_idleIcon);
        stack.Children.Add(_idleTitle);
        stack.Children.Add(_idleDesc);
        return stack;
    }

    private DockPanel BuildViewportContent()
    {
        var dock = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(_inputFeedbackText, Dock.Bottom);
        dock.Children.Add(_inputFeedbackText);
        dock.Children.Add(_screenImage);
        return dock;
    }

    private Grid BuildStageHeader()
    {
        var left = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, VerticalAlignment = VerticalAlignment.Center };
        left.Children.Add(_stageTitle);
        left.Children.Add(_telemetryBadge);
        var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(_toggleAccessBtn);
        right.Children.Add(_snapshotBtn);
        right.Children.Add(_disconnectBtn);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 12 };
        Grid.SetColumn(left, 0);
        Grid.SetColumn(right, 1);
        grid.Children.Add(left);
        grid.Children.Add(right);
        return grid;
    }

    private void UpdateActiveTexts(ILocalizer localizer)
    {
        var peerName = _controller.ActiveSession?.Peer.Name.Value ?? "Maview";
        var titleArgs = new Dictionary<string, object?>(StringComparer.Ordinal) { ["peer"] = peerName };
        _stageTitle.Text = localizer.Format(CommonKeys.LiveStageTitle, titleArgs);
        var snapshot = _controller.GetTelemetrySnapshot();
        var telArgs = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["fps"] = snapshot.Fps,
            ["kb"] = snapshot.KilobytesPerSecond
        };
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
        if (shouldRun && !_frameTimer.IsEnabled)
        {
            _frameTimer.Start();
            _ = RenderNextFrameAsync();
            return;
        }

        if (!shouldRun && _frameTimer.IsEnabled)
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
        FrameBitmapRenderer.CopyFrameToBitmap(lease.Memory.Span, _canvasBitmap);
        if (_localizer is not null)
        {
            UpdateActiveTexts(_localizer);
        }

        _screenImage.InvalidateVisual();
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
        if (_localizer is null || _theme is null)
        {
            return;
        }

        var pt = e.GetPosition(_screenViewport);
        var granted = _controller.TryInjectInput((int)pt.X, (int)pt.Y, 1);
        var args = new Dictionary<string, object?>(StringComparer.Ordinal) { ["x"] = (int)pt.X, ["y"] = (int)pt.Y };
        _inputFeedbackText.Text = granted
            ? _localizer.Format(CommonKeys.LiveInputGranted, args)
            : _localizer[CommonKeys.LiveInputBlocked];
        _inputFeedbackText.Foreground = ThemeBrushMap.Resolve(_theme, granted ? ThemeToken.Success : ThemeToken.Warning);
    }
}

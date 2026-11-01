using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Domain;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;
using RemoteDesk.Transport;

namespace RemoteDesk.Desktop.Controls;

internal sealed class ActiveSessionBanner : Border
{
    private readonly ActiveSessionController _controller;
    private readonly Action? _onOpenStage;
    private readonly Border _pulseBadge = new()
    {
        CornerRadius = new CornerRadius(6),
        Padding = new Thickness(8, 3),
        VerticalAlignment = VerticalAlignment.Center
    };

    private readonly Border _peerAvatar = new()
    {
        Width = 36,
        Height = 36,
        CornerRadius = new CornerRadius(10),
        VerticalAlignment = VerticalAlignment.Center
    };

    private readonly Border _accessBadge = new()
    {
        CornerRadius = new CornerRadius(7),
        Padding = new Thickness(10, 5),
        Cursor = new Cursor(StandardCursorType.Hand),
        VerticalAlignment = VerticalAlignment.Center
    };

    private readonly PathIcon _shieldIcon;
    private readonly PathIcon _monitorIcon;
    private readonly TextBlock _liveBadgeText = new() { FontSize = 10.5, FontWeight = FontWeight.Bold };
    private readonly TextBlock _peerText = new() { FontSize = 13.5, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _peerMetaText = new() { FontSize = 11.5, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _accessText = new() { FontSize = 11.5, FontWeight = FontWeight.SemiBold };
    private readonly Button _collapseBtn = new()
    {
        Content = "—",
        Width = 26,
        Height = 26,
        Padding = new Thickness(0),
        CornerRadius = new CornerRadius(6),
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center
    };

    private readonly Button _openStageBtn = new()
    {
        Padding = new Thickness(10, 6),
        CornerRadius = new CornerRadius(7),
        FontSize = 11.5,
        FontWeight = FontWeight.SemiBold
    };

    private readonly Button _disconnectBtn = new()
    {
        Padding = new Thickness(12, 6),
        CornerRadius = new CornerRadius(7),
        FontSize = 11.5,
        FontWeight = FontWeight.Bold
    };

    private readonly StackPanel _bodyStack = new() { Spacing = 10, Margin = new Thickness(0, 10, 0, 0) };
    private Action? _onLayoutChanged;
    private bool _isFloatingWidget;
    private bool _isCollapsed;

    public ActiveSessionBanner(ActiveSessionController controller, Action? onOpenStage = null)
    {
        ArgumentNullException.ThrowIfNull(controller);
        _controller = controller;
        _onOpenStage = onOpenStage;
        _shieldIcon = VectorIconFactory.Create(LucideIconKind.Shield, 15, Brushes.White);
        _monitorIcon = VectorIconFactory.Create(LucideIconKind.Monitor, 17, Brushes.White);
        _pulseBadge.Child = _liveBadgeText;
        _peerAvatar.Child = _monitorIcon;
        _accessBadge.Child = _accessText;
        ConfigureContainerStyle();
        WireBannerEvents();
        Child = BuildWidgetLayout();
    }

    public void ConfigureAsFloatingWidget(Action onLayoutChanged)
    {
        ArgumentNullException.ThrowIfNull(onLayoutChanged);
        _isFloatingWidget = true;
        _onLayoutChanged = onLayoutChanged;
        Margin = new Thickness(0);
    }

    public void ApplyResponsiveLayout(double availableWidth) =>
        Width = availableWidth < 440 ? Math.Max(260, availableWidth - 28) : 348;

    public void RefreshBanner(ILocalizer localizer, ThemeDefinition theme, bool isOnStageTab = false)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        ArgumentNullException.ThrowIfNull(theme);
        var session = _controller.ActiveSession;
        IsVisible = session is not null && (_isFloatingWidget || !isOnStageTab);
        if (session is null)
        {
            return;
        }

        _openStageBtn.IsVisible = !isOnStageTab || _isFloatingWidget;
        UpdateBannerTexts(session, localizer);
        ApplyTheme(theme);
    }

    public void ApplyTheme(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        Background = ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated);
        BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.SessionActiveIndicator);
        _pulseBadge.Background = ThemeBrushMap.Resolve(theme, ThemeToken.SessionActiveIndicator);
        _liveBadgeText.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
        _shieldIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.SessionActiveIndicator);
        _peerAvatar.Background = ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle);
        _monitorIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _peerText.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _peerMetaText.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        StyleButtons(theme);
    }

    private void ConfigureContainerStyle()
    {
        HorizontalAlignment = HorizontalAlignment.Right;
        VerticalAlignment = VerticalAlignment.Bottom;
        Margin = new Thickness(16, 0, 22, 22);
        Width = 348;
        CornerRadius = new CornerRadius(14);
        Padding = new Thickness(14, 12);
        BorderThickness = new Thickness(1.5);
        IsVisible = false;
    }

    private void WireBannerEvents()
    {
        _collapseBtn.Click += (_, _) => ToggleCollapsed();
        _openStageBtn.Click += (_, _) => _onOpenStage?.Invoke();
        _accessBadge.PointerPressed += async (_, e) =>
        {
            e.Handled = true;
            await _controller.ToggleActiveAccessLevelAsync(CancellationToken.None).ConfigureAwait(true);
        };
        _disconnectBtn.Click += async (_, _) =>
            await _controller.DisconnectActiveAsync(CancellationToken.None).ConfigureAwait(true);
    }

    private void ToggleCollapsed()
    {
        _isCollapsed = !_isCollapsed;
        _bodyStack.IsVisible = !_isCollapsed;
        _collapseBtn.Content = _isCollapsed ? "+" : "—";
        _onLayoutChanged?.Invoke();
    }

    private void StyleButtons(ThemeDefinition theme)
    {
        _collapseBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        _collapseBtn.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _accessBadge.Background = ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle);
        _accessText.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _openStageBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        _openStageBtn.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _disconnectBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Danger);
        _disconnectBtn.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
    }

    private void UpdateBannerTexts(SessionRecord session, ILocalizer localizer)
    {
        _liveBadgeText.Text = localizer[CommonKeys.StatusSessionActive];
        var args = new Dictionary<string, object?>(StringComparer.Ordinal) { ["peer"] = session.Peer.Name.Value };
        _peerText.Text = localizer.Format(SecurityKeys.IndicatorActive, args);
        var routeKey = ResolveRouteKey(_controller.GetTelemetrySnapshot().RouteMode);
        _peerMetaText.Text = $"{session.Peer.Id.Value} • {localizer[routeKey]}";
        var isFull = _controller.GetActiveAccessLevel() == SessionAccessLevel.FullControl;
        _accessText.Text = localizer[isFull ? SecurityKeys.AccessFullControl : SecurityKeys.AccessViewOnly];
        ToolTip.SetTip(_accessBadge, localizer[CommonKeys.LiveToggleControl]);
        ToolTip.SetTip(_collapseBtn, localizer[CommonKeys.LiveToggleDrawer]);
        AutomationProperties.SetName(_accessBadge, localizer[isFull ? SecurityKeys.AccessFullControl : SecurityKeys.AccessViewOnly]);
        AutomationProperties.SetName(_collapseBtn, localizer[CommonKeys.LiveToggleDrawer]);
        AutomationProperties.SetName(_openStageBtn, localizer[CommonKeys.LiveOpenStage]);
        AutomationProperties.SetName(_disconnectBtn, localizer[CommonKeys.ActionDisconnect]);
        _openStageBtn.Content = localizer[CommonKeys.LiveOpenStage];
        _disconnectBtn.Content = localizer[CommonKeys.ActionDisconnect];
    }

    private static LocaleKey ResolveRouteKey(TransportRouteMode mode) =>
        mode switch
        {
            TransportRouteMode.DirectPeerTls => CommonKeys.TransportModeDirect,
            TransportRouteMode.SignalingRelay => CommonKeys.TransportModeRelay,
            _ => CommonKeys.TransportModeLoopback
        };

    private StackPanel BuildWidgetLayout()
    {
        var headerGrid = BuildHeaderRow();
        _bodyStack.Children.Add(BuildPeerIdentityRow());
        _bodyStack.Children.Add(BuildActionsRow());
        var root = new StackPanel();
        root.Children.Add(headerGrid);
        root.Children.Add(_bodyStack);
        return root;
    }

    private Grid BuildHeaderRow()
    {
        var left = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        left.Children.Add(_shieldIcon);
        left.Children.Add(_pulseBadge);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 8 };
        Grid.SetColumn(left, 0);
        Grid.SetColumn(_collapseBtn, 1);
        grid.Children.Add(left);
        grid.Children.Add(_collapseBtn);
        return grid;
    }

    private Grid BuildPeerIdentityRow()
    {
        var textCol = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
        textCol.Children.Add(_peerText);
        textCol.Children.Add(_peerMetaText);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 10 };
        Grid.SetColumn(_peerAvatar, 0);
        Grid.SetColumn(textCol, 1);
        grid.Children.Add(_peerAvatar);
        grid.Children.Add(textCol);
        return grid;
    }

    private WrapPanel BuildActionsRow()
    {
        _accessBadge.Margin = new Thickness(0, 0, 6, 4);
        _openStageBtn.Margin = new Thickness(0, 0, 6, 4);
        _disconnectBtn.Margin = new Thickness(0, 0, 0, 4);
        var row = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(_accessBadge);
        row.Children.Add(_openStageBtn);
        row.Children.Add(_disconnectBtn);
        return row;
    }
}

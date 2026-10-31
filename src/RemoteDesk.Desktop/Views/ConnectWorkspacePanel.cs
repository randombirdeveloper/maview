using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Controls;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Domain;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Security.Pairing;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;
using RemoteDesk.Transport;

namespace RemoteDesk.Desktop.Views;

internal sealed class ConnectWorkspacePanel : StackPanel
{
    private static readonly string[] QuickTargets = ["739 104 825", "518 209 441", "309 884 112"];
    private readonly ActiveSessionController _controller;
    private readonly UserPreferencesStore _preferences;
    private readonly HostIdentityCard _hostCard;
    private readonly LiveSessionStagePanel _liveStage;
    private readonly Grid _topCardsGrid = new() { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 22, RowSpacing = 18 };
    private readonly Border _remoteCard = new() { CornerRadius = new CornerRadius(16), Padding = new Thickness(20), BorderThickness = new Thickness(1) };
    private readonly Border _statusBanner = new() { CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 8), BorderThickness = new Thickness(1), IsVisible = false };
    private readonly TextBlock _statusBannerText = new() { FontSize = 12.5, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _remoteTitle = new() { FontSize = 19, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _remoteSubtitle = new() { FontSize = 12.5, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _quickPeersLabel = new() { FontSize = 11, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _connectLabel = new() { FontSize = 15, FontWeight = FontWeight.Bold };
    private readonly WrapPanel _quickPeersRow = new() { Orientation = Orientation.Horizontal };
    private readonly PathIcon _connectIcon;
    private readonly Button _connectBtn = new() { Padding = new Thickness(18, 12), CornerRadius = new CornerRadius(10), HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly StyledTextInput _peerInput = new(LucideIconKind.Monitor, "739 104 825");
    private readonly StyledTextInput _codeInput;
    private readonly StyledCheckBox _thumbnailCheck;
    private readonly StyledCheckBox _unattendedCheck;
    private string _lastSyncedHostCode = string.Empty;

    public ConnectWorkspacePanel(ActiveSessionController controller, UserPreferencesStore preferences)
    {
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(preferences);
        _controller = controller;
        _preferences = preferences;
        _hostCard = new HostIdentityCard(controller, preferences);
        _liveStage = new LiveSessionStagePanel(controller);
        _lastSyncedHostCode = $"Mvw-{controller.CurrentPairingCode.Value}";
        _codeInput = new StyledTextInput(LucideIconKind.Key, _lastSyncedHostCode);
        _statusBanner.Child = _statusBannerText;
        Spacing = 22;
        _connectIcon = VectorIconFactory.Create(LucideIconKind.Link, 16, Brushes.White);
        _thumbnailCheck = CreateBoundCheck(preferences, CommonKeys.OptionCaptureThumbnail, true);
        _unattendedCheck = CreateBoundCheck(preferences, CommonKeys.OptionUnattended, false);
        WireConnectInputs();
        Children.Add(_statusBanner);
        Children.Add(BuildTopCardsGrid());
        Children.Add(_liveStage);
    }

    public void ApplyResponsiveLayout(double availableWidth)
    {
        _liveStage.ApplyResponsiveLayout(availableWidth);
        if (availableWidth < 680)
        {
            _topCardsGrid.ColumnDefinitions = new ColumnDefinitions("*");
            _topCardsGrid.RowDefinitions = new RowDefinitions("Auto,Auto");
            Grid.SetColumn(_hostCard, 0);
            Grid.SetRow(_hostCard, 0);
            Grid.SetColumn(_remoteCard, 0);
            Grid.SetRow(_remoteCard, 1);
            return;
        }

        _topCardsGrid.ColumnDefinitions = new ColumnDefinitions("*,*");
        _topCardsGrid.RowDefinitions = new RowDefinitions("Auto");
        Grid.SetColumn(_hostCard, 0);
        Grid.SetRow(_hostCard, 0);
        Grid.SetColumn(_remoteCard, 1);
        Grid.SetRow(_remoteCard, 0);
    }

    public void RefreshPanel(ILocalizer localizer, ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        ArgumentNullException.ThrowIfNull(theme);
        SyncCodeInputIfUntouched();
        SyncPreferenceToggles();
        UpdateStagePlacement();
        _hostCard.SyncPasswordText();
        ApplyLocalization(localizer);
        ApplyTheme(theme);
        UpdateStatusBanner(localizer, theme);
        _liveStage.RefreshStage(localizer, theme);
    }

    public void ApplyLocalization(ILocalizer localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        _hostCard.ApplyLocalization(localizer);
        _remoteTitle.Text = localizer[CommonKeys.RemoteTitle];
        _remoteSubtitle.Text = localizer[CommonKeys.RemoteSubtitle];
        _peerInput.ConfigureText(localizer[CommonKeys.RemotePeerInput], localizer[CommonKeys.RemotePeerPlaceholder]);
        _quickPeersLabel.Text = localizer[CommonKeys.RemoteQuickPeers];
        _codeInput.ConfigureText(localizer[CommonKeys.RemoteCodeInput], localizer[CommonKeys.RemoteCodePlaceholder]);
        _thumbnailCheck.SetLabel(localizer[CommonKeys.OptionCaptureThumbnail]);
        _unattendedCheck.SetLabel(localizer[CommonKeys.OptionUnattended]);
        _connectLabel.Text = localizer[CommonKeys.ActionConnect];
        _liveStage.ApplyLocalization(localizer);
    }

    public void ApplyTheme(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        _hostCard.ApplyTheme(theme);
        StyleRemoteCard(theme);
        RebuildQuickTargetChips(theme);
        _peerInput.ApplyTheme(theme);
        _codeInput.ApplyTheme(theme);
        _thumbnailCheck.ApplyTheme(theme);
        _unattendedCheck.ApplyTheme(theme);
        _liveStage.ApplyTheme(theme);
    }

    private void WireConnectInputs()
    {
        _peerInput.Submitted = () => _ = StartOutgoingAsync();
        _codeInput.Submitted = () => _ = StartOutgoingAsync();
        _connectBtn.Click += async (_, _) => await StartOutgoingAsync().ConfigureAwait(true);
    }

    private Task<bool> StartOutgoingAsync() =>
        _controller.StartOutgoingWithCodeAsync(_peerInput.Text, _codeInput.Text, CancellationToken.None);

    private void SyncPreferenceToggles()
    {
        _thumbnailCheck.SetChecked(_preferences.GetFlag(CommonKeys.OptionCaptureThumbnail, true));
        _unattendedCheck.SetChecked(_preferences.GetFlag(CommonKeys.OptionUnattended, false));
    }

    private void UpdateStagePlacement()
    {
        var activeFirst = _controller.ActiveSession is not null;
        var expectedFirst = activeFirst ? (Control)_liveStage : _topCardsGrid;
        if (Children.Count == 3 && ReferenceEquals(Children[1], expectedFirst))
        {
            return;
        }

        Children.Clear();
        Children.Add(_statusBanner);
        Children.Add(activeFirst ? _liveStage : _topCardsGrid);
        Children.Add(activeFirst ? _topCardsGrid : _liveStage);
    }

    private static StyledCheckBox CreateBoundCheck(UserPreferencesStore preferences, LocaleKey key, bool fallback) =>
        new(preferences.GetFlag(key, fallback), val => preferences.SetFlag(key, val));

    private void SyncCodeInputIfUntouched()
    {
        var currentFormatted = $"Mvw-{_controller.CurrentPairingCode.Value}";
        var currentInputNorm = PairingCodeParser.Normalize(_codeInput.Text);
        var lastSyncedNorm = PairingCodeParser.Normalize(_lastSyncedHostCode);
        if (string.IsNullOrWhiteSpace(currentInputNorm) ||
            string.Equals(currentInputNorm, lastSyncedNorm, StringComparison.Ordinal))
        {
            _codeInput.SetText(currentFormatted);
        }

        _lastSyncedHostCode = currentFormatted;
    }

    private void UpdateStatusBanner(ILocalizer localizer, ThemeDefinition theme)
    {
        if (_controller.LastErrorKey is { } errorKey)
        {
            var args = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["peer"] = _controller.LastErrorPeerId ?? _peerInput.Text
            };
            _statusBannerText.Text = localizer.Format(errorKey, args);
            StyleStatusBanner(theme, ThemeToken.Danger);
            _statusBanner.IsVisible = true;
            return;
        }

        if (_controller.ActiveSession is { } active)
        {
            var modeKey = ResolveRouteModeKey(_controller.GetTelemetrySnapshot().RouteMode);
            var args = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["peer"] = active.Peer.Name.Value,
                ["mode"] = localizer[modeKey]
            };
            _statusBannerText.Text = localizer.Format(CommonKeys.StatusConnectedBanner, args);
            StyleStatusBanner(theme, ThemeToken.Success);
            _statusBanner.IsVisible = true;
            return;
        }

        _statusBanner.IsVisible = false;
    }

    private static LocaleKey ResolveRouteModeKey(TransportRouteMode routeMode) =>
        routeMode switch
        {
            TransportRouteMode.DirectPeerTls => CommonKeys.TransportModeDirect,
            TransportRouteMode.SignalingRelay => CommonKeys.TransportModeRelay,
            _ => CommonKeys.TransportModeLoopback
        };

    private void StyleStatusBanner(ThemeDefinition theme, ThemeToken accentToken)
    {
        var accent = ThemeBrushMap.Resolve(theme, accentToken);
        _statusBanner.Background = ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated);
        _statusBanner.BorderBrush = accent;
        _statusBannerText.Foreground = accent;
    }

    private Grid BuildTopCardsGrid()
    {
        _remoteCard.Child = BuildRemoteStack();
        Grid.SetColumn(_hostCard, 0);
        Grid.SetColumn(_remoteCard, 1);
        _topCardsGrid.Children.Add(_hostCard);
        _topCardsGrid.Children.Add(_remoteCard);
        return _topCardsGrid;
    }

    private StackPanel BuildRemoteStack()
    {
        var btnContent = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, HorizontalAlignment = HorizontalAlignment.Center };
        btnContent.Children.Add(_connectIcon);
        btnContent.Children.Add(_connectLabel);
        _connectBtn.Content = btnContent;
        var stack = new StackPanel { Spacing = 11 };
        stack.Children.Add(_remoteTitle);
        stack.Children.Add(_remoteSubtitle);
        stack.Children.Add(_peerInput);
        stack.Children.Add(_quickPeersLabel);
        stack.Children.Add(_quickPeersRow);
        stack.Children.Add(_codeInput);
        stack.Children.Add(_thumbnailCheck);
        stack.Children.Add(_unattendedCheck);
        stack.Children.Add(_connectBtn);
        return stack;
    }

    private void StyleRemoteCard(ThemeDefinition theme)
    {
        _remoteCard.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        _remoteCard.BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Border);
        _remoteTitle.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _remoteSubtitle.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        _quickPeersLabel.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        _connectBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        var onPrimary = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
        _connectIcon.Foreground = onPrimary;
        _connectLabel.Foreground = onPrimary;
    }

    private void RebuildQuickTargetChips(ThemeDefinition theme)
    {
        _quickPeersRow.Children.Clear();
        foreach (var target in QuickTargets)
        {
            var chip = new Button
            {
                Content = target,
                Padding = new Thickness(10, 5),
                Margin = new Thickness(0, 0, 8, 6),
                CornerRadius = new CornerRadius(6),
                FontSize = 12,
                FontWeight = FontWeight.SemiBold,
                Background = ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle),
                Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary)
            };
            var captured = target;
            chip.Click += (_, _) => _peerInput.SetText(captured);
            _quickPeersRow.Children.Add(chip);
        }
    }
}

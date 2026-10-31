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
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Views;

internal sealed class ConnectWorkspacePanel : StackPanel
{
    private static readonly string[] QuickTargets = ["739 104 825", "518 209 441", "309 884 112"];
    private readonly ActiveSessionController _controller;
    private readonly HostIdentityCard _hostCard;
    private readonly LiveSessionStagePanel _liveStage;
    private readonly Border _remoteCard = new() { CornerRadius = new CornerRadius(16), Padding = new Thickness(24), BorderThickness = new Thickness(1) };
    private readonly TextBlock _remoteTitle = new() { FontSize = 20, FontWeight = FontWeight.Bold };
    private readonly TextBlock _remoteSubtitle = new() { FontSize = 13, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _quickPeersLabel = new() { FontSize = 11, FontWeight = FontWeight.Bold };
    private readonly TextBlock _connectLabel = new() { FontSize = 15, FontWeight = FontWeight.Bold };
    private readonly StackPanel _quickPeersRow = new() { Orientation = Orientation.Horizontal, Spacing = 8 };
    private readonly PathIcon _connectIcon;
    private readonly Button _connectBtn = new() { Padding = new Thickness(18, 12), CornerRadius = new CornerRadius(10), HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly StyledTextInput _peerInput = new(LucideIconKind.Monitor, "739 104 825");
    private readonly StyledTextInput _codeInput = new(LucideIconKind.Key, "Mvw-841920");
    private readonly StyledCheckBox _thumbnailCheck;
    private readonly StyledCheckBox _unattendedCheck;

    public ConnectWorkspacePanel(ActiveSessionController controller, UserPreferencesStore preferences)
    {
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(preferences);
        _controller = controller;
        _hostCard = new HostIdentityCard(controller, preferences);
        _liveStage = new LiveSessionStagePanel(controller);
        Spacing = 22;
        _connectIcon = VectorIconFactory.Create(LucideIconKind.Link, 16, Brushes.White);
        _thumbnailCheck = CreateBoundCheck(preferences, CommonKeys.OptionCaptureThumbnail, true);
        _unattendedCheck = CreateBoundCheck(preferences, CommonKeys.OptionUnattended, false);
        _connectBtn.Click += async (_, _) =>
            await _controller.StartOutgoingAsync(_peerInput.Text, null, CancellationToken.None).ConfigureAwait(true);
        Children.Add(BuildTopCardsGrid());
        Children.Add(_liveStage);
    }

    public void RefreshPanel(ILocalizer localizer, ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        ArgumentNullException.ThrowIfNull(theme);
        _hostCard.SyncPasswordText();
        ApplyLocalization(localizer);
        ApplyTheme(theme);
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

    private static StyledCheckBox CreateBoundCheck(UserPreferencesStore preferences, LocaleKey key, bool fallback) =>
        new(preferences.GetFlag(key, fallback), val => preferences.SetFlag(key, val));

    private Grid BuildTopCardsGrid()
    {
        _remoteCard.Child = BuildRemoteStack();
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 22 };
        Grid.SetColumn(_hostCard, 0);
        Grid.SetColumn(_remoteCard, 1);
        grid.Children.Add(_hostCard);
        grid.Children.Add(_remoteCard);
        return grid;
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

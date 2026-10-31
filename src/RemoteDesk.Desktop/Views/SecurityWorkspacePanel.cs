using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Controls;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Views;

internal sealed class SecurityWorkspacePanel : StackPanel
{
    private readonly DesktopAppServices _services;
    private readonly ExtensionHostCard _extensionCard;
    private readonly AuditTrailCard _auditCard;
    private readonly Border _unattendedCard = new()
    {
        CornerRadius = new CornerRadius(16),
        Padding = new Thickness(22),
        BorderThickness = new Thickness(1)
    };

    private readonly TextBlock _unattendedTitle = new() { FontSize = 17, FontWeight = FontWeight.Bold };
    private readonly TextBlock _unattendedDesc = new() { FontSize = 12.5, TextWrapping = TextWrapping.Wrap };
    private readonly StyledCheckBox _unattendedToggle;
    private readonly StyledTextInput _trustedPeerInput = new(LucideIconKind.Shield, "482 910 337");
    private readonly Button _approvePeerBtn = new()
    {
        Padding = new Thickness(14, 9),
        CornerRadius = new CornerRadius(8),
        HorizontalAlignment = HorizontalAlignment.Left
    };

    private readonly WrapPanel _trustedPeersWrap = new() { Orientation = Orientation.Horizontal };
    private ILocalizer? _localizer;
    private ThemeDefinition? _theme;

    public SecurityWorkspacePanel(DesktopAppServices services)
    {
        ArgumentNullException.ThrowIfNull(services);
        _services = services;
        _extensionCard = new ExtensionHostCard(services.ExtensionBootstrapper);
        _auditCard = new AuditTrailCard(services);
        _unattendedToggle = new StyledCheckBox(
            services.Preferences.GetFlag(CommonKeys.OptionUnattended, false),
            val => services.Preferences.SetFlag(CommonKeys.OptionUnattended, val));
        Spacing = 20;
        _approvePeerBtn.Click += (_, _) => ApproveInputPeer();
        _unattendedCard.Child = BuildUnattendedStack();
        Children.Add(BuildTopRowGrid());
        Children.Add(_auditCard);
    }

    public Task ReloadDataAsync() => _auditCard.ReloadAuditAsync();

    public void RefreshPanel(ILocalizer localizer, ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        ArgumentNullException.ThrowIfNull(theme);
        _localizer = localizer;
        _theme = theme;
        ApplyUnattendedLocalization(localizer);
        ApplyUnattendedTheme(theme);
        _extensionCard.RefreshCard(localizer, theme);
        _auditCard.RefreshCard(localizer, theme);
    }

    private Grid BuildTopRowGrid()
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 20 };
        Grid.SetColumn(_unattendedCard, 0);
        Grid.SetColumn(_extensionCard, 1);
        grid.Children.Add(_unattendedCard);
        grid.Children.Add(_extensionCard);
        return grid;
    }

    private StackPanel BuildUnattendedStack()
    {
        var stack = new StackPanel { Spacing = 12 };
        stack.Children.Add(_unattendedTitle);
        stack.Children.Add(_unattendedDesc);
        stack.Children.Add(_unattendedToggle);
        stack.Children.Add(_trustedPeerInput);
        stack.Children.Add(_approvePeerBtn);
        stack.Children.Add(_trustedPeersWrap);
        return stack;
    }

    private void ApplyUnattendedLocalization(ILocalizer localizer)
    {
        _unattendedTitle.Text = localizer[SecurityKeys.UnattendedCardTitle];
        _unattendedDesc.Text = localizer[SecurityKeys.UnattendedCardDesc];
        _unattendedToggle.SetLabel(localizer[CommonKeys.OptionUnattended]);
        _trustedPeerInput.ConfigureText(
            localizer[SecurityKeys.UnattendedPeerInput],
            localizer[CommonKeys.RemotePeerPlaceholder]);
        _approvePeerBtn.Content = localizer[SecurityKeys.UnattendedAddPeer];
    }

    private void ApplyUnattendedTheme(ThemeDefinition theme)
    {
        _unattendedCard.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        _unattendedCard.BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Border);
        _unattendedTitle.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _unattendedDesc.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        _unattendedToggle.ApplyTheme(theme);
        _trustedPeerInput.ApplyTheme(theme);
        _approvePeerBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _approvePeerBtn.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
        RebuildTrustedPeerBadges(theme);
    }

    private void ApproveInputPeer()
    {
        _services.Preferences.ApprovePeer(_trustedPeerInput.Text);
        if (_theme is not null)
        {
            RebuildTrustedPeerBadges(_theme);
        }
    }

    private void RebuildTrustedPeerBadges(ThemeDefinition theme)
    {
        _trustedPeersWrap.Children.Clear();
        foreach (var peer in _services.Preferences.TrustedPeers)
        {
            _trustedPeersWrap.Children.Add(new Border
            {
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10, 5),
                Margin = new Thickness(0, 0, 8, 8),
                Background = ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle),
                BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Primary),
                BorderThickness = new Thickness(1),
                Child = new TextBlock
                {
                    Text = peer,
                    FontSize = 12,
                    FontWeight = FontWeight.Bold,
                    Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary)
                }
            });
        }
    }
}

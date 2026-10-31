using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Domain;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Controls;

internal sealed class ActiveSessionBanner : Border
{
    private readonly ActiveSessionController _controller;
    private readonly Border _pulseBadge = new()
    {
        CornerRadius = new CornerRadius(6),
        Padding = new Thickness(8, 4),
        VerticalAlignment = VerticalAlignment.Center
    };

    private readonly Border _accessBadge = new()
    {
        CornerRadius = new CornerRadius(6),
        Padding = new Thickness(10, 4),
        VerticalAlignment = VerticalAlignment.Center
    };

    private readonly PathIcon _shieldIcon;
    private readonly TextBlock _liveBadgeText = new() { FontSize = 11, FontWeight = FontWeight.Bold };
    private readonly TextBlock _peerText = new() { FontSize = 14, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _accessText = new() { FontSize = 12, FontWeight = FontWeight.SemiBold };
    private readonly Button _disconnectBtn = new()
    {
        Padding = new Thickness(14, 7),
        CornerRadius = new CornerRadius(8),
        VerticalAlignment = VerticalAlignment.Center
    };

    private ILocalizer? _localizer;

    public ActiveSessionBanner(ActiveSessionController controller)
    {
        ArgumentNullException.ThrowIfNull(controller);
        _controller = controller;
        _shieldIcon = VectorIconFactory.Create(LucideIconKind.Shield, 16, Brushes.White);
        _pulseBadge.Child = _liveBadgeText;
        _accessBadge.Child = _accessText;
        _accessBadge.Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand);
        _accessBadge.PointerPressed += async (_, _) =>
            await _controller.ToggleActiveAccessLevelAsync(CancellationToken.None).ConfigureAwait(true);
        CornerRadius = new CornerRadius(12);
        Padding = new Thickness(16, 10);
        BorderThickness = new Thickness(1.5);
        IsVisible = false;
        _disconnectBtn.Click += async (_, _) => await _controller.DisconnectActiveAsync(CancellationToken.None).ConfigureAwait(true);
        Child = BuildRowGrid();
    }

    public void RefreshBanner(ILocalizer localizer, ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        ArgumentNullException.ThrowIfNull(theme);
        _localizer = localizer;
        var session = _controller.ActiveSession;
        IsVisible = session is not null;
        if (session is null)
        {
            return;
        }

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
        _peerText.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _accessBadge.Background = ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle);
        _accessText.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _disconnectBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Danger);
        _disconnectBtn.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
    }

    private void UpdateBannerTexts(SessionRecord session, ILocalizer localizer)
    {
        _liveBadgeText.Text = localizer[CommonKeys.StatusSessionActive];
        var args = new Dictionary<string, object?>(StringComparer.Ordinal) { ["peer"] = session.Peer.Name.Value };
        _peerText.Text = localizer.Format(SecurityKeys.IndicatorActive, args);
        var access = _controller.GetActiveAccessLevel();
        _accessText.Text = localizer[access == SessionAccessLevel.FullControl
            ? SecurityKeys.AccessFullControl
            : SecurityKeys.AccessViewOnly];
        ToolTip.SetTip(_accessBadge, localizer[CommonKeys.LiveToggleControl]);
        _disconnectBtn.Content = localizer[CommonKeys.ActionDisconnect];
    }

    private Grid BuildRowGrid()
    {
        var left = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*"),
            ColumnSpacing = 10,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(_shieldIcon, 0);
        Grid.SetColumn(_pulseBadge, 1);
        Grid.SetColumn(_peerText, 2);
        left.Children.Add(_shieldIcon);
        left.Children.Add(_pulseBadge);
        left.Children.Add(_peerText);
        var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(_accessBadge);
        right.Children.Add(_disconnectBtn);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 12 };
        Grid.SetColumn(left, 0);
        Grid.SetColumn(right, 1);
        grid.Children.Add(left);
        grid.Children.Add(right);
        return grid;
    }
}

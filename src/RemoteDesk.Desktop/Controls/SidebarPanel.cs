using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Controls;

internal sealed class SidebarPanel : Border
{
    private readonly Border _brandBadge = new()
    {
        Width = 42,
        Height = 42,
        CornerRadius = new CornerRadius(10),
        HorizontalAlignment = HorizontalAlignment.Left
    };

    private readonly Border _statusPill = new()
    {
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(10, 6),
        Margin = new Thickness(0, 0, 0, 14),
        BorderThickness = new Thickness(1)
    };

    private readonly Border _statusDot = new()
    {
        Width = 8,
        Height = 8,
        CornerRadius = new CornerRadius(4),
        VerticalAlignment = VerticalAlignment.Center
    };

    private readonly PathIcon _brandIcon;
    private readonly StackPanel _brandTextCol = new() { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _brandTitle = new() { FontSize = 19, FontWeight = FontWeight.Bold };
    private readonly TextBlock _brandSubtitle = new() { FontSize = 11, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _statusText = new() { FontSize = 11.5, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };

    private readonly Grid _brandRow = new()
    {
        ColumnDefinitions = new ColumnDefinitions("Auto,*"),
        ColumnSpacing = 12,
        Margin = new Thickness(2, 0, 2, 10)
    };

    private readonly Grid _statusRow = new()
    {
        ColumnDefinitions = new ColumnDefinitions("Auto,*"),
        ColumnSpacing = 8,
        VerticalAlignment = VerticalAlignment.Center
    };

    private readonly List<SidebarItemButton> _navItems = [];
    private bool _isCompact;

    public SidebarPanel(Action<int> onNavigate)
    {
        ArgumentNullException.ThrowIfNull(onNavigate);
        Width = 268;
        Padding = new Thickness(18, 22);
        BorderThickness = new Thickness(0, 0, 1, 0);
        _brandIcon = VectorIconFactory.Create(LucideIconKind.Monitor, 21, Brushes.White);
        _brandBadge.Child = _brandIcon;
        _statusPill.Child = BuildStatusRow();
        BuildNavButtons(onNavigate);
        Child = BuildTopStack();
    }

    public void SelectIndex(int index)
    {
        for (var i = 0; i < _navItems.Count; i++)
        {
            _navItems[i].IsActive = i == index;
        }
    }

    public void SetCompactMode(bool isCompact)
    {
        if (_isCompact == isCompact)
        {
            return;
        }

        _isCompact = isCompact;
        Width = isCompact ? 78 : 268;
        Padding = isCompact ? new Thickness(12, 18) : new Thickness(18, 22);
        _brandTextCol.IsVisible = !isCompact;
        _statusText.IsVisible = !isCompact;
        _brandRow.ColumnDefinitions = new ColumnDefinitions(isCompact ? "*" : "Auto,*");
        _brandBadge.HorizontalAlignment = isCompact ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        _statusRow.ColumnDefinitions = new ColumnDefinitions(isCompact ? "*" : "Auto,*");
        _statusDot.HorizontalAlignment = isCompact ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        foreach (var item in _navItems)
        {
            item.SetCompactMode(isCompact);
        }
    }

    public void ApplyLocalization(ILocalizer localizer, bool isSessionActive = false)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        _brandTitle.Text = localizer[CommonKeys.AppTitle];
        _brandSubtitle.Text = localizer[CommonKeys.AppSubtitle];
        _statusText.Text = localizer[isSessionActive ? CommonKeys.StatusSessionActive : CommonKeys.StatusOnline];
        ToolTip.SetTip(_statusPill, localizer[isSessionActive ? CommonKeys.StatusSessionActive : CommonKeys.StatusReady]);
        _navItems[0].SetTitle(localizer[CommonKeys.NavConnect]);
        _navItems[1].SetTitle(localizer[CommonKeys.LiveOpenStage]);
        _navItems[2].SetTitle(localizer[CommonKeys.NavSessions]);
        _navItems[3].SetTitle(localizer[CommonKeys.NavSecurity]);
        _navItems[4].SetTitle(localizer[CommonKeys.NavSettings]);
    }

    public void ApplyTheme(ThemeDefinition theme, bool isSessionActive = false)
    {
        ArgumentNullException.ThrowIfNull(theme);
        Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Border);
        _brandBadge.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _brandIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
        _brandTitle.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _brandSubtitle.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        _statusPill.Background = ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated);
        _statusPill.BorderBrush = ThemeBrushMap.Resolve(theme, isSessionActive ? ThemeToken.SessionActiveIndicator : ThemeToken.Border);
        _statusDot.Background = ThemeBrushMap.Resolve(theme, isSessionActive ? ThemeToken.SessionActiveIndicator : ThemeToken.Success);
        _statusText.Foreground = ThemeBrushMap.Resolve(theme, isSessionActive ? ThemeToken.TextPrimary : ThemeToken.TextSecondary);
        foreach (var item in _navItems)
        {
            item.ApplyTheme(theme);
        }
    }

    private Grid BuildStatusRow()
    {
        Grid.SetColumn(_statusDot, 0);
        Grid.SetColumn(_statusText, 1);
        _statusRow.Children.Add(_statusDot);
        _statusRow.Children.Add(_statusText);
        return _statusRow;
    }

    private void BuildNavButtons(Action<int> onNavigate)
    {
        _navItems.Add(new SidebarItemButton(LucideIconKind.Monitor, () => onNavigate(0)) { IsActive = true });
        _navItems.Add(new SidebarItemButton(LucideIconKind.Activity, () => onNavigate(1)));
        _navItems.Add(new SidebarItemButton(LucideIconKind.History, () => onNavigate(2)));
        _navItems.Add(new SidebarItemButton(LucideIconKind.Shield, () => onNavigate(3)));
        _navItems.Add(new SidebarItemButton(LucideIconKind.Settings, () => onNavigate(4)));
    }

    private StackPanel BuildTopStack()
    {
        var stack = new StackPanel { Spacing = 6 };
        stack.Children.Add(BuildBrandRow());
        stack.Children.Add(_statusPill);
        foreach (var item in _navItems)
        {
            stack.Children.Add(item);
        }

        return stack;
    }

    private Grid BuildBrandRow()
    {
        _brandTextCol.Children.Add(_brandTitle);
        _brandTextCol.Children.Add(_brandSubtitle);
        Grid.SetColumn(_brandBadge, 0);
        Grid.SetColumn(_brandTextCol, 1);
        _brandRow.Children.Add(_brandBadge);
        _brandRow.Children.Add(_brandTextCol);
        return _brandRow;
    }
}

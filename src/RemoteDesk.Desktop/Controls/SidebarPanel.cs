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
        CornerRadius = new CornerRadius(12)
    };

    private readonly Border _statusPill = new()
    {
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(10, 7),
        BorderThickness = new Thickness(1),
        Margin = new Thickness(0, 0, 0, 12)
    };

    private readonly Border _statusDot = new()
    {
        Width = 8,
        Height = 8,
        CornerRadius = new CornerRadius(4),
        VerticalAlignment = VerticalAlignment.Center
    };

    private readonly PathIcon _brandIcon;
    private readonly PathIcon _modalBtnIcon;
    private readonly StackPanel _brandTextCol = new() { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _brandTitle = new() { FontSize = 19, FontWeight = FontWeight.Bold };
    private readonly TextBlock _brandSubtitle = new() { FontSize = 11, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _statusText = new() { FontSize = 11.5, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _modalBtnLabel = new() { FontSize = 13, FontWeight = FontWeight.Bold };
    private readonly Button _previewModalBtn = new()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch,
        Padding = new Thickness(14, 11),
        CornerRadius = new CornerRadius(10)
    };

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

    public SidebarPanel(Action<int> onNavigate, Action onSimulateIncoming)
    {
        ArgumentNullException.ThrowIfNull(onNavigate);
        ArgumentNullException.ThrowIfNull(onSimulateIncoming);
        Width = 268;
        Padding = new Thickness(18, 22);
        BorderThickness = new Thickness(0, 0, 1, 0);
        _brandIcon = VectorIconFactory.Create(LucideIconKind.Monitor, 21, Brushes.White);
        _modalBtnIcon = VectorIconFactory.Create(LucideIconKind.UserCheck, 16, Brushes.White);
        _brandBadge.Child = _brandIcon;
        _statusPill.Child = BuildStatusRow();
        _previewModalBtn.Click += (_, _) => onSimulateIncoming();
        BuildNavButtons(onNavigate);
        Child = BuildDockLayout();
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
        _modalBtnLabel.IsVisible = !isCompact;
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
        _modalBtnLabel.Text = localizer[CommonKeys.ModalPreviewButton];
        ToolTip.SetTip(_previewModalBtn, localizer[CommonKeys.ModalPreviewButton]);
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
        StyleNavAndFooter(theme);
    }

    private void StyleNavAndFooter(ThemeDefinition theme)
    {
        foreach (var item in _navItems)
        {
            item.ApplyTheme(theme);
        }

        _previewModalBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _modalBtnIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
        _modalBtnLabel.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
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

    private DockPanel BuildDockLayout()
    {
        var dock = new DockPanel { LastChildFill = true };
        var btnRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Center };
        btnRow.Children.Add(_modalBtnIcon);
        btnRow.Children.Add(_modalBtnLabel);
        _previewModalBtn.Content = btnRow;
        DockPanel.SetDock(_previewModalBtn, Dock.Bottom);
        dock.Children.Add(_previewModalBtn);
        dock.Children.Add(BuildTopStack());
        return dock;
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

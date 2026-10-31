using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Controls;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Desktop.Views;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop;

internal sealed class MainWindow : Window
{
    private readonly ILocalizationService _localization;
    private readonly IThemeService _themeService;
    private readonly SidebarPanel _sidebar;
    private readonly ConnectWorkspacePanel _connectPanel;
    private readonly SessionHistoryPanel _historyPanel;
    private readonly AppearanceWorkspacePanel _appearancePanel;
    private readonly CustomModalOverlay _modalOverlay = new();
    private readonly Border _statusBadge = new()
    {
        CornerRadius = new CornerRadius(20),
        Padding = new Thickness(12, 6),
        BorderThickness = new Thickness(1)
    };

    private readonly TextBlock _pageTitle = new() { FontSize = 24, FontWeight = FontWeight.Bold };
    private readonly TextBlock _statusText = new() { FontSize = 12, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center };
    private readonly PathIcon _shieldBadgeIcon;
    private readonly PathIcon _activityIcon;

    public MainWindow(ILocalizationService localization, IThemeService themeService)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(themeService);
        _localization = localization;
        _themeService = themeService;
        _shieldBadgeIcon = VectorIconFactory.Create(LucideIconKind.Lock, 20, Brushes.White);
        _activityIcon = VectorIconFactory.Create(LucideIconKind.Activity, 14, Brushes.White);
        _sidebar = new SidebarPanel(SwitchTab, ShowConsentPreviewModal);
        _connectPanel = new ConnectWorkspacePanel(ShowOutgoingConnectionModal);
        _historyPanel = new SessionHistoryPanel(ShowOutgoingConnectionModal);
        _appearancePanel = new AppearanceWorkspacePanel(localization, themeService, RefreshAll);
        Width = 1160;
        Height = 760;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Content = BuildRootShell();
        RefreshAll();
    }

    private Grid BuildRootShell()
    {
        var mainGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        Grid.SetColumn(_sidebar, 0);
        var contentScroll = BuildMainContentScroll();
        Grid.SetColumn(contentScroll, 1);
        mainGrid.Children.Add(_sidebar);
        mainGrid.Children.Add(contentScroll);
        var rootLayer = new Grid();
        rootLayer.Children.Add(mainGrid);
        rootLayer.Children.Add(_modalOverlay);
        return rootLayer;
    }

    private ScrollViewer BuildMainContentScroll()
    {
        var stack = new StackPanel { Spacing = 22, Margin = new Thickness(28, 24) };
        stack.Children.Add(BuildTopHeaderGrid());
        stack.Children.Add(_connectPanel);
        stack.Children.Add(_historyPanel);
        stack.Children.Add(_appearancePanel);
        return new ScrollViewer { Content = stack };
    }

    private Grid BuildTopHeaderGrid()
    {
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, VerticalAlignment = VerticalAlignment.Center };
        titleRow.Children.Add(_shieldBadgeIcon);
        titleRow.Children.Add(_pageTitle);
        var statusRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        statusRow.Children.Add(_activityIcon);
        statusRow.Children.Add(_statusText);
        _statusBadge.Child = statusRow;
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        Grid.SetColumn(titleRow, 0);
        Grid.SetColumn(_statusBadge, 1);
        grid.Children.Add(titleRow);
        grid.Children.Add(_statusBadge);
        return grid;
    }

    private void SwitchTab(int index)
    {
        _sidebar.SelectIndex(index);
        _connectPanel.IsVisible = index is 0 or 2;
        _historyPanel.IsVisible = index is 0 or 1;
        _appearancePanel.IsVisible = index is 0 or 3;
        ApplyTheme();
    }

    private void ShowConsentPreviewModal()
    {
        var args = new Dictionary<string, object?>(StringComparer.Ordinal) { ["peer"] = "Workstation-PRO (482 910 337)" };
        var promptText = _localization.Format(SecurityKeys.ConsentPrompt, args);
        _modalOverlay.ShowModal(_localization[CommonKeys.ModalConsentTitle], promptText);
    }

    private void ShowOutgoingConnectionModal(string peerIdText)
    {
        var peer = string.IsNullOrWhiteSpace(peerIdText) ? "739 104 825" : peerIdText;
        _historyPanel.AddSession(peer);
        var args = new Dictionary<string, object?>(StringComparer.Ordinal) { ["peer"] = peer };
        var activeText = _localization.Format(SecurityKeys.IndicatorActive, args);
        _modalOverlay.ShowModal(_localization[CommonKeys.ModalConnectedTitle], activeText);
    }

    private void RefreshAll()
    {
        ApplyLocalization();
        ApplyTheme();
    }

    private void ApplyLocalization()
    {
        Title = _localization[CommonKeys.AppTitle];
        _pageTitle.Text = _localization[CommonKeys.AppSubtitle];
        _statusText.Text = _localization[CommonKeys.StatusOnline];
        _sidebar.ApplyLocalization(_localization);
        _connectPanel.ApplyLocalization(_localization);
        _historyPanel.ApplyLocalization(_localization);
        _appearancePanel.ApplyLocalization();
        _modalOverlay.ApplyLocalization(_localization);
    }

    private void ApplyTheme()
    {
        var theme = _themeService.CurrentTheme;
        Background = ThemeBrushMap.Resolve(theme, ThemeToken.Background);
        _shieldBadgeIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _pageTitle.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _statusBadge.Background = ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle);
        _statusBadge.BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _activityIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _statusText.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _sidebar.ApplyTheme(theme);
        _connectPanel.ApplyTheme(theme);
        _historyPanel.ApplyTheme(theme);
        _appearancePanel.ApplyTheme(theme);
        _modalOverlay.ApplyTheme(theme);
    }
}

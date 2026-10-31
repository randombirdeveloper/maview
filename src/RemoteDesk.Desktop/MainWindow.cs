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
    private readonly AppearanceWorkspacePanel _appearancePanel;
    private readonly CustomModalOverlay _modalOverlay = new();
    private readonly Border _historyCard = new() { CornerRadius = new CornerRadius(12), Padding = new Thickness(22), BorderThickness = new Thickness(1) };
    private readonly TextBlock _pageTitle = new() { FontSize = 24, FontWeight = FontWeight.Bold };
    private readonly TextBlock _sessionsHeader = new() { FontSize = 18, FontWeight = FontWeight.Bold };
    private readonly TextBlock _sessionsEmpty = new() { FontSize = 14 };
    private readonly PathIcon _shieldBadgeIcon;

    public MainWindow(ILocalizationService localization, IThemeService themeService)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(themeService);
        _localization = localization;
        _themeService = themeService;
        _shieldBadgeIcon = VectorIconFactory.Create(LucideIconKind.Lock, 18, Brushes.White);
        _sidebar = new SidebarPanel(SwitchTab, ShowConsentPreviewModal);
        _connectPanel = new ConnectWorkspacePanel(ShowOutgoingConnectionModal);
        _appearancePanel = new AppearanceWorkspacePanel(localization, themeService, RefreshAll);
        Width = 1120;
        Height = 720;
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
        _historyCard.Child = BuildHistoryStack();
        var stack = new StackPanel { Spacing = 20, Margin = new Thickness(28, 24) };
        stack.Children.Add(BuildTopHeaderRow());
        stack.Children.Add(_connectPanel);
        stack.Children.Add(_appearancePanel);
        stack.Children.Add(_historyCard);
        return new ScrollViewer { Content = stack };
    }

    private StackPanel BuildTopHeaderRow()
    {
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            VerticalAlignment = VerticalAlignment.Center
        };
        row.Children.Add(_shieldBadgeIcon);
        row.Children.Add(_pageTitle);
        return row;
    }

    private StackPanel BuildHistoryStack()
    {
        var stack = new StackPanel { Spacing = 10 };
        stack.Children.Add(_sessionsHeader);
        stack.Children.Add(_sessionsEmpty);
        return stack;
    }

    private void SwitchTab(int index)
    {
        _sidebar.SelectIndex(index);
        _connectPanel.IsVisible = index is 0 or 2;
        _historyCard.IsVisible = index is 0 or 1;
        _appearancePanel.IsVisible = index is 0 or 3;
        ApplyTheme();
    }

    private void ShowConsentPreviewModal()
    {
        var args = new Dictionary<string, object?>(StringComparer.Ordinal) { ["peer"] = "Workstation-PRO (482910337)" };
        var promptText = _localization.Format(SecurityKeys.ConsentPrompt, args);
        _modalOverlay.ShowModal(_localization[CommonKeys.ModalConsentTitle], promptText);
    }

    private void ShowOutgoingConnectionModal(string peerIdText)
    {
        var peer = string.IsNullOrWhiteSpace(peerIdText) ? "739104825" : peerIdText;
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
        _sessionsHeader.Text = _localization[SessionKeys.ListTitle];
        _sessionsEmpty.Text = _localization[SessionKeys.ListEmpty];
        _sidebar.ApplyLocalization(_localization);
        _connectPanel.ApplyLocalization(_localization);
        _appearancePanel.ApplyLocalization();
        _modalOverlay.ApplyLocalization(_localization);
    }

    private void ApplyTheme()
    {
        var theme = _themeService.CurrentTheme;
        Background = ThemeBrushMap.Resolve(theme, ThemeToken.Background);
        _shieldBadgeIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _pageTitle.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _historyCard.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        _historyCard.BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Border);
        _sessionsHeader.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _sessionsEmpty.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        _sidebar.ApplyTheme(theme);
        _connectPanel.ApplyTheme(theme);
        _appearancePanel.ApplyTheme(theme);
        _modalOverlay.ApplyTheme(theme);
    }
}

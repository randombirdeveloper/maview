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
using RemoteDesk.Theming.Composition;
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
    private readonly ThemeStudioModal _themeStudioModal;
    private readonly Button _quickPaletteBtn = new()
    {
        Width = 40,
        Height = 40,
        CornerRadius = new CornerRadius(12),
        Padding = new Thickness(0),
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center
    };

    private readonly TextBlock _pageTitle = new() { FontSize = 24, FontWeight = FontWeight.Bold };
    private readonly PathIcon _shieldBadgeIcon;
    private readonly PathIcon _paletteQuickIcon;

    public MainWindow(ILocalizationService localization, IThemeService themeService)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(themeService);
        _localization = localization;
        _themeService = themeService;
        _shieldBadgeIcon = VectorIconFactory.Create(LucideIconKind.Lock, 20, Brushes.White);
        _paletteQuickIcon = VectorIconFactory.Create(LucideIconKind.Palette, 19, Brushes.White);
        _themeStudioModal = new ThemeStudioModal(localization, themeService, RefreshAll);
        _sidebar = new SidebarPanel(SwitchTab, ShowConsentPreviewModal);
        _connectPanel = new ConnectWorkspacePanel(ShowOutgoingConnectionModal);
        _historyPanel = new SessionHistoryPanel(ShowOutgoingConnectionModal);
        _appearancePanel = new AppearanceWorkspacePanel(localization, themeService, RefreshAll, OpenThemeStudio);
        _quickPaletteBtn.Content = _paletteQuickIcon;
        _quickPaletteBtn.Click += (_, _) => OpenThemeStudio();
        Width = 1220;
        Height = 800;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Content = BuildRootShell();
        RefreshAll();
    }

    private void OpenThemeStudio() => _themeStudioModal.ShowStudio();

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
        rootLayer.Children.Add(_themeStudioModal);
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
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        Grid.SetColumn(titleRow, 0);
        Grid.SetColumn(_quickPaletteBtn, 1);
        grid.Children.Add(titleRow);
        grid.Children.Add(_quickPaletteBtn);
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
        _sidebar.ApplyLocalization(_localization);
        _connectPanel.ApplyLocalization(_localization);
        _historyPanel.ApplyLocalization(_localization);
        _appearancePanel.ApplyLocalization();
        _modalOverlay.ApplyLocalization(_localization);
    }

    private void ApplyTheme()
    {
        var theme = _themeService.CurrentTheme;
        ApplyHeaderTheme(theme);
        _sidebar.ApplyTheme(theme);
        _connectPanel.ApplyTheme(theme);
        _historyPanel.ApplyTheme(theme);
        _appearancePanel.ApplyTheme(theme);
        _themeStudioModal.RefreshStudio(theme);
        _modalOverlay.ApplyTheme(theme);
    }

    private void ApplyHeaderTheme(ThemeDefinition theme)
    {
        Background = ThemeBrushMap.Resolve(theme, ThemeToken.Background);
        _shieldBadgeIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _pageTitle.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _quickPaletteBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated);
        _paletteQuickIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
    }
}

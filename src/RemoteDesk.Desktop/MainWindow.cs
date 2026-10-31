using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Controls;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Desktop.Views;
using RemoteDesk.Domain;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

using CommonKeys = RemoteDesk.Localization.Keys.CommonKeys;

namespace RemoteDesk.Desktop;

internal sealed class MainWindow : Window
{
    private readonly DesktopAppServices _services;
    private readonly ActiveSessionController _sessionController;
    private readonly SessionBootstrapSeeder _seeder;
    private readonly SidebarPanel _sidebar;
    private readonly ActiveSessionBanner _activeBanner;
    private readonly ConnectWorkspacePanel _connectPanel;
    private readonly SessionHistoryPanel _historyPanel;
    private readonly SecurityWorkspacePanel _securityPanel;
    private readonly AppearanceWorkspacePanel _appearancePanel;
    private readonly CustomModalOverlay _modalOverlay = new();
    private readonly ThemeStudioModal _themeStudioModal;
    private readonly Border _headerBadge = new()
    {
        CornerRadius = new CornerRadius(12),
        Width = 42,
        Height = 42,
        VerticalAlignment = VerticalAlignment.Center
    };

    private readonly Button _quickPaletteBtn = new()
    {
        Width = 42,
        Height = 42,
        CornerRadius = new CornerRadius(12),
        Padding = new Thickness(0),
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center
    };

    private readonly TextBlock _pageTitle = new() { FontSize = 23, FontWeight = FontWeight.Bold };
    private readonly TextBlock _pageSubtitle = new() { FontSize = 12.5 };
    private readonly PathIcon _shieldBadgeIcon;
    private readonly PathIcon _paletteQuickIcon;
    private int _activeTabIndex;

    public MainWindow(
        DesktopAppServices services,
        ActiveSessionController sessionController,
        SessionBootstrapSeeder seeder)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(sessionController);
        ArgumentNullException.ThrowIfNull(seeder);
        _services = services;
        _sessionController = sessionController;
        _seeder = seeder;
        _shieldBadgeIcon = VectorIconFactory.Create(LucideIconKind.Lock, 20, Brushes.White);
        _paletteQuickIcon = VectorIconFactory.Create(LucideIconKind.Palette, 19, Brushes.White);
        _headerBadge.Child = _shieldBadgeIcon;
        _themeStudioModal = new ThemeStudioModal(services.Localization, services.ThemeService, RefreshAll);
        _activeBanner = new ActiveSessionBanner(sessionController);
        _sidebar = new SidebarPanel(SwitchTab, TriggerIncomingSimulation);
        _connectPanel = new ConnectWorkspacePanel(sessionController, services.Preferences);
        _historyPanel = new SessionHistoryPanel(services, sessionController, ReconnectFromHistory);
        _securityPanel = new SecurityWorkspacePanel(services);
        _appearancePanel = new AppearanceWorkspacePanel(services, RefreshAll, OpenThemeStudio);
        ConfigureWindowShell();
    }

    private void ConfigureWindowShell()
    {
        _services.ConsentBridge.AttachHandler((prompt, _) =>
            _modalOverlay.RequestConsentAsync(prompt, _services.Localization));
        _sessionController.Subscribe(OnSessionStateChanged);
        _quickPaletteBtn.Content = _paletteQuickIcon;
        _quickPaletteBtn.Click += (_, _) => OpenThemeStudio();
        Width = 1260;
        Height = 830;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Content = BuildRootShell();
        SwitchTab(0);
        Opened += async (_, _) => await InitializeAsync().ConfigureAwait(true);
    }

    private async Task InitializeAsync()
    {
        await _seeder.InitializeAsync(CancellationToken.None).ConfigureAwait(true);
        await _historyPanel.ReloadFromDatabaseAsync().ConfigureAwait(true);
        await _securityPanel.ReloadDataAsync().ConfigureAwait(true);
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
        var stack = new StackPanel { Spacing = 20, Margin = new Thickness(30, 24) };
        stack.Children.Add(_activeBanner);
        stack.Children.Add(BuildTopHeaderGrid());
        stack.Children.Add(_connectPanel);
        stack.Children.Add(_historyPanel);
        stack.Children.Add(_securityPanel);
        stack.Children.Add(_appearancePanel);
        return new ScrollViewer { Content = stack };
    }

    private Grid BuildTopHeaderGrid()
    {
        var titles = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
        titles.Children.Add(_pageTitle);
        titles.Children.Add(_pageSubtitle);
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 14, VerticalAlignment = VerticalAlignment.Center };
        titleRow.Children.Add(_headerBadge);
        titleRow.Children.Add(titles);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        Grid.SetColumn(titleRow, 0);
        Grid.SetColumn(_quickPaletteBtn, 1);
        grid.Children.Add(titleRow);
        grid.Children.Add(_quickPaletteBtn);
        return grid;
    }

    private void SwitchTab(int index)
    {
        _activeTabIndex = index;
        _sidebar.SelectIndex(index);
        _connectPanel.IsVisible = index == 0;
        _historyPanel.IsVisible = index == 1;
        _securityPanel.IsVisible = index == 2;
        _appearancePanel.IsVisible = index == 3;
        RefreshAll();
    }

    private async void TriggerIncomingSimulation()
    {
        var started = await _sessionController.StartIncomingSimulationAsync(CancellationToken.None).ConfigureAwait(true);
        if (started)
        {
            SwitchTab(0);
        }
    }

    private async void ReconnectFromHistory(SessionRecord session)
    {
        var started = await _sessionController.StartOutgoingAsync(
            session.Peer.Id.Value,
            session.Peer.Name.Value,
            CancellationToken.None).ConfigureAwait(true);
        if (started)
        {
            SwitchTab(0);
        }
    }

    private async void OnSessionStateChanged()
    {
        await _historyPanel.ReloadFromDatabaseAsync().ConfigureAwait(true);
        await _securityPanel.ReloadDataAsync().ConfigureAwait(true);
        RefreshAll();
    }

    private void RefreshAll()
    {
        ApplyLocalization();
        ApplyTheme();
    }

    private void ApplyLocalization()
    {
        var loc = _services.Localization;
        Title = loc[CommonKeys.AppTitle];
        _pageTitle.Text = ResolveActiveTabTitle(loc);
        _pageSubtitle.Text = loc[CommonKeys.AppSubtitle];
        _sidebar.ApplyLocalization(loc);
        _connectPanel.ApplyLocalization(loc);
        _historyPanel.ApplyLocalization(loc);
        _appearancePanel.ApplyLocalization();
        _modalOverlay.ApplyLocalization(loc);
    }

    private string ResolveActiveTabTitle(RemoteDesk.Localization.Abstractions.ILocalizer loc) =>
        _activeTabIndex switch
        {
            1 => loc[CommonKeys.NavSessions],
            2 => loc[CommonKeys.NavSecurity],
            3 => loc[CommonKeys.NavSettings],
            _ => loc[CommonKeys.NavConnect]
        };

    private void ApplyTheme()
    {
        var theme = _services.ThemeService.CurrentTheme;
        var loc = _services.Localization;
        ApplyHeaderTheme(theme);
        _activeBanner.RefreshBanner(loc, theme);
        _sidebar.ApplyTheme(theme);
        _connectPanel.RefreshPanel(loc, theme);
        _historyPanel.ApplyTheme(theme);
        _securityPanel.RefreshPanel(loc, theme);
        _appearancePanel.ApplyTheme(theme);
        _themeStudioModal.RefreshStudio(theme);
        _modalOverlay.ApplyTheme(theme);
    }

    private void ApplyHeaderTheme(ThemeDefinition theme)
    {
        Background = ThemeBrushMap.Resolve(theme, ThemeToken.Background);
        _headerBadge.Background = ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle);
        _shieldBadgeIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _pageTitle.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _pageSubtitle.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        _quickPaletteBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated);
        _paletteQuickIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
    }
}

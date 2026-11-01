using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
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
    private const int LiveStageTabIndex = 1;
    private readonly DesktopAppServices _services;
    private readonly ActiveSessionController _sessionController;
    private readonly SessionBootstrapSeeder _seeder;
    private readonly WindowTrayCoordinator _trayCoordinator;
    private readonly SidebarPanel _sidebar;
    private readonly ActiveSessionWidgetWindow _desktopWidget;
    private readonly ConnectWorkspacePanel _connectPanel;
    private readonly LiveSessionStagePanel _liveStagePanel;
    private readonly SessionHistoryPanel _historyPanel;
    private readonly SecurityWorkspacePanel _securityPanel;
    private readonly AppearanceWorkspacePanel _appearancePanel;
    private readonly CustomModalOverlay _modalOverlay = new();
    private readonly ThemeStudioModal _themeStudioModal;
    private readonly Border _headerBadge = new() { CornerRadius = new CornerRadius(12), Width = 42, Height = 42, VerticalAlignment = VerticalAlignment.Center };
    private readonly Button _quickPaletteBtn = new() { Width = 42, Height = 42, CornerRadius = new CornerRadius(12), Padding = new Thickness(0), HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center };
    private readonly TextBlock _pageTitle = new() { FontSize = 23, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _pageSubtitle = new() { FontSize = 12.5, TextWrapping = TextWrapping.Wrap };
    private readonly StackPanel _contentStack = new() { Spacing = 20, Margin = new Thickness(30, 24) };
    private readonly ScrollViewer _contentScroll = new();
    private readonly Grid _topHeaderGrid;
    private readonly PathIcon _shieldBadgeIcon;
    private readonly PathIcon _paletteQuickIcon;
    private int _activeTabIndex;
    private bool _isFullScreen;

    public MainWindow(
        DesktopAppServices services,
        ActiveSessionController sessionController,
        SessionBootstrapSeeder seeder)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(sessionController);
        ArgumentNullException.ThrowIfNull(seeder);
        (_services, _sessionController, _seeder) = (services, sessionController, seeder);
        _trayCoordinator = new WindowTrayCoordinator(this, services);
        _shieldBadgeIcon = VectorIconFactory.Create(LucideIconKind.Lock, 20, Brushes.White);
        _paletteQuickIcon = VectorIconFactory.Create(LucideIconKind.Palette, 19, Brushes.White);
        _headerBadge.Child = _shieldBadgeIcon;
        _topHeaderGrid = BuildTopHeaderGrid();
        _themeStudioModal = new ThemeStudioModal(services.Localization, services.ThemeService, RefreshAll);
        _desktopWidget = new ActiveSessionWidgetWindow(sessionController, OpenLiveStageFromWidget);
        _sidebar = new SidebarPanel(SwitchTab);
        _connectPanel = new ConnectWorkspacePanel(sessionController, services.Preferences, () => SwitchTab(LiveStageTabIndex));
        _liveStagePanel = new LiveSessionStagePanel(sessionController, () => SwitchTab(0)) { Margin = new Thickness(16, 14) };
        _liveStagePanel.OnToggleFullScreen = ToggleFullScreen;
        _historyPanel = new SessionHistoryPanel(services, sessionController, ReconnectFromHistory);
        _securityPanel = new SecurityWorkspacePanel(services, RefreshAll);
        _appearancePanel = new AppearanceWorkspacePanel(services, RefreshAll, OpenThemeStudio);
        ConfigureWindowShell();
    }

    private void ConfigureWindowShell()
    {
        WireServiceEvents();
        _quickPaletteBtn.Content = _paletteQuickIcon;
        _quickPaletteBtn.Click += (_, _) => OpenThemeStudio();
        (MinWidth, MinHeight, Width, Height) = (760, 560, 1260, 830);
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        if (_services.Preferences.IsStartMinimizedEnabled)
        {
            WindowState = WindowState.Minimized;
        }

        _trayCoordinator.SyncTaskbarVisibility();
        Content = BuildRootShell();
        UpdateResponsiveLayout();
        SwitchTab(0);
    }

    private void WireServiceEvents()
    {
        _services.ConsentBridge.AttachHandler((prompt, _) =>
            _modalOverlay.RequestConsentAsync(
                prompt,
                _services.Localization,
                allowed => _services.Preferences.SetFlag(CommonKeys.OptionFileTransfer, allowed)));
        _sessionController.Subscribe(OnSessionStateChanged);
        _services.Preferences.Subscribe(RefreshAll);
        var localeSub = _services.Localization.Subscribe(_ => RefreshAll());
        var themeSub = _services.ThemeService.Subscribe(_ => RefreshAll());
        SizeChanged += (_, _) => UpdateResponsiveLayout();
        PropertyChanged += (_, e) => { if (e.Property == WindowStateProperty) { _trayCoordinator.SyncTaskbarVisibility(); } };
        Opened += async (_, _) => await InitializeAsync().ConfigureAwait(true);
        Closing += async (_, _) => await _sessionController.DisconnectActiveAsync(CancellationToken.None).ConfigureAwait(true);
        Closed += (_, _) => { _desktopWidget.Shutdown(); _sessionController.AttachHostWindow(IntPtr.Zero); localeSub.Dispose(); themeSub.Dispose(); };
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.F11 && _activeTabIndex == LiveStageTabIndex)
            {
                ToggleFullScreen();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape && _isFullScreen)
            {
                ToggleFullScreen();
                e.Handled = true;
            }
        };
    }

    private void OpenLiveStageFromWidget()
    {
        if (WindowState == WindowState.Minimized) { WindowState = WindowState.Normal; }
        Show();
        Activate();
        SwitchTab(LiveStageTabIndex);
    }

    private void UpdateResponsiveLayout()
    {
        var windowWidth = Bounds.Width > 0 ? Bounds.Width : Width;
        var compactSidebar = windowWidth < 980;
        _sidebar.SetCompactMode(compactSidebar);
        var sidebarWidth = compactSidebar ? 78.0 : 268.0;
        var marginX = windowWidth < 900 ? 18.0 : 30.0;
        _contentStack.Margin = new Thickness(marginX, 22);
        var contentWidth = Math.Max(360.0, windowWidth - sidebarWidth - (marginX * 2));
        _connectPanel.ApplyResponsiveLayout(contentWidth);
        _liveStagePanel.ApplyResponsiveLayout(_isFullScreen ? windowWidth : Math.Max(360.0, windowWidth - sidebarWidth - 32.0));
        _historyPanel.ApplyResponsiveLayout(contentWidth);
        _securityPanel.ApplyResponsiveLayout(contentWidth);
        _appearancePanel.ApplyResponsiveLayout(contentWidth);
        _themeStudioModal.ApplyResponsiveLayout(windowWidth);
    }

    private async Task InitializeAsync()
    {
        _sessionController.AttachHostWindow(TryGetPlatformHandle()?.Handle ?? IntPtr.Zero);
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
        Grid.SetColumn(_liveStagePanel, 1);
        mainGrid.Children.AddRange([_sidebar, contentScroll, _liveStagePanel]);
        var rootLayer = new Grid();
        rootLayer.Children.AddRange([mainGrid, _themeStudioModal, _modalOverlay]);
        return rootLayer;
    }

    private ScrollViewer BuildMainContentScroll()
    {
        _contentStack.Children.AddRange([_topHeaderGrid, _connectPanel, _historyPanel, _securityPanel, _appearancePanel]);
        _contentScroll.Content = _contentStack;
        return _contentScroll;
    }

    private Grid BuildTopHeaderGrid()
    {
        var titles = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center, Children = { _pageTitle, _pageSubtitle } };
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 14 };
        Grid.SetColumn(_headerBadge, 0);
        Grid.SetColumn(titles, 1);
        Grid.SetColumn(_quickPaletteBtn, 2);
        grid.Children.AddRange([_headerBadge, titles, _quickPaletteBtn]);
        return grid;
    }

    private void ToggleFullScreen()
    {
        _isFullScreen = !_isFullScreen;
        WindowState = _isFullScreen ? WindowState.FullScreen : WindowState.Normal;
        _sidebar.IsVisible = !_isFullScreen;
        _topHeaderGrid.IsVisible = !_isFullScreen;
        _liveStagePanel.Margin = _isFullScreen ? new Thickness(0) : new Thickness(16, 14);
        _liveStagePanel.SetFullScreenMode(_isFullScreen);
        UpdateResponsiveLayout();
    }

    private void SwitchTab(int index)
    {
        if (_isFullScreen && index != LiveStageTabIndex) { ToggleFullScreen(); }
        _activeTabIndex = index;
        _sidebar.SelectIndex(index);
        _contentScroll.IsVisible = index != LiveStageTabIndex;
        _liveStagePanel.IsVisible = index == LiveStageTabIndex;
        _connectPanel.IsVisible = index == 0;
        _historyPanel.IsVisible = index == 2;
        _securityPanel.IsVisible = index == 3;
        _appearancePanel.IsVisible = index == 4;
        UpdateResponsiveLayout();
        RefreshAll();
    }

    public void SelectTab(int index) => SwitchTab(index);

    private async void ReconnectFromHistory(SessionRecord session)
    {
        var started = await _sessionController.StartOutgoingAsync(session.Peer.Id.Value, session.Peer.Name.Value, CancellationToken.None).ConfigureAwait(true);
        if (started) { SwitchTab(LiveStageTabIndex); }
    }

    private async void OnSessionStateChanged()
    {
        await _historyPanel.ReloadFromDatabaseAsync().ConfigureAwait(true);
        await _securityPanel.ReloadDataAsync().ConfigureAwait(true);
        UpdateResponsiveLayout();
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
        var isActive = _sessionController.ActiveSession is not null;
        Title = loc[CommonKeys.AppTitle];
        _pageTitle.Text = ResolveActiveTabTitle(loc);
        _pageSubtitle.Text = loc[CommonKeys.AppSubtitle];
        ToolTip.SetTip(_quickPaletteBtn, loc[RemoteDesk.Localization.Keys.SettingsKeys.ThemeStudioButton]);
        AutomationProperties.SetName(_quickPaletteBtn, loc[RemoteDesk.Localization.Keys.SettingsKeys.ThemeStudioButton]);
        _sidebar.ApplyLocalization(loc, isActive);
        _connectPanel.ApplyLocalization(loc);
        _liveStagePanel.ApplyLocalization(loc);
        _historyPanel.ApplyLocalization(loc);
        _appearancePanel.ApplyLocalization();
        _modalOverlay.ApplyLocalization(loc);
    }

    private string ResolveActiveTabTitle(RemoteDesk.Localization.Abstractions.ILocalizer loc) =>
        _activeTabIndex switch
        {
            1 => loc[CommonKeys.LiveOpenStage],
            2 => loc[CommonKeys.NavSessions],
            3 => loc[CommonKeys.NavSecurity],
            4 => loc[CommonKeys.NavSettings],
            _ => loc[CommonKeys.NavConnect]
        };

    private void ApplyTheme()
    {
        var theme = _services.ThemeService.CurrentTheme;
        var loc = _services.Localization;
        var isActive = _sessionController.ActiveSession is not null;
        var isOnStageTab = _activeTabIndex == LiveStageTabIndex;
        ApplyHeaderTheme(theme);
        _trayCoordinator.Refresh(theme);
        _desktopWidget.SyncWidget(loc, theme, isOnStageTab);
        _sidebar.ApplyTheme(theme, isActive);
        _connectPanel.RefreshPanel(loc, theme);
        _liveStagePanel.RefreshStage(loc, theme);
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

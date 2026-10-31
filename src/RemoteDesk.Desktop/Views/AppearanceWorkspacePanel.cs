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

internal sealed class AppearanceWorkspacePanel : StackPanel
{
    private readonly ILocalizationService _localization;
    private readonly LanguageDropdownControl _languageDropdown;
    private readonly SettingsCategoryCard _systemCard;
    private readonly SettingsCategoryCard _performanceCard;
    private readonly SettingsCategoryCard _securityCard;
    private readonly Grid _controlsGrid = new() { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 24, RowSpacing = 16 };
    private readonly Grid _categoriesGrid = new() { ColumnDefinitions = new ColumnDefinitions("*,*,*"), ColumnSpacing = 16, RowSpacing = 16 };
    private readonly StackPanel _langColumn;
    private readonly StackPanel _studioColumn;
    private readonly Border _topCard = new()
    {
        CornerRadius = new CornerRadius(16),
        Padding = new Thickness(24),
        BorderThickness = new Thickness(1)
    };

    private readonly TextBlock _settingsHeader = new() { FontSize = 18, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _settingsSubtitle = new() { FontSize = 13, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _languageLabel = new() { FontSize = 14, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _languageDesc = new() { FontSize = 12, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _studioLabel = new() { FontSize = 14, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _studioDesc = new() { FontSize = 12, TextWrapping = TextWrapping.Wrap };
    private readonly Button _openStudioBtn = new()
    {
        Width = 44,
        Height = 44,
        Padding = new Thickness(0),
        CornerRadius = new CornerRadius(12),
        HorizontalAlignment = HorizontalAlignment.Left,
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center
    };

    private readonly PathIcon _paletteIcon;

    public AppearanceWorkspacePanel(
        DesktopAppServices services,
        Action onChanged,
        Action onOpenStudio)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(onChanged);
        ArgumentNullException.ThrowIfNull(onOpenStudio);
        _localization = services.Localization;
        _paletteIcon = VectorIconFactory.Create(LucideIconKind.Palette, 20, Brushes.White);
        _languageDropdown = new LanguageDropdownControl(services.Localization, services.ThemeService, onChanged);
        _openStudioBtn.Content = _paletteIcon;
        _openStudioBtn.Click += (_, _) => onOpenStudio();
        _langColumn = BuildLanguageColumn();
        _studioColumn = BuildStudioColumn();
        _systemCard = CreateSystemCard(services.Preferences);
        _performanceCard = CreatePerformanceCard(services.Preferences);
        _securityCard = CreateSecurityCard(services.Preferences);
        Spacing = 18;
        _topCard.Child = BuildTopCardContent();
        Children.Add(_topCard);
        Children.Add(BuildCategoriesGrid());
    }

    public void ApplyResponsiveLayout(double availableWidth)
    {
        ArrangeControlsGrid(availableWidth < 680);
        ArrangeCategoriesGrid(availableWidth < 880);
    }

    public void ApplyLocalization()
    {
        _settingsHeader.Text = _localization[SettingsKeys.Title];
        _settingsSubtitle.Text = _localization[SettingsKeys.Subtitle];
        _languageLabel.Text = _localization[SettingsKeys.LanguageLabel];
        _languageDesc.Text = _localization[SettingsKeys.LanguageDesc];
        _studioLabel.Text = _localization[SettingsKeys.ThemeStudioTitle];
        _studioDesc.Text = _localization[SettingsKeys.ThemeStudioSubtitle];
        ToolTip.SetTip(_openStudioBtn, _localization[SettingsKeys.ThemeStudioButton]);
        _systemCard.SyncPreferences();
        _performanceCard.SyncPreferences();
        _securityCard.SyncPreferences();
        _systemCard.ApplyLocalization(_localization);
        _performanceCard.ApplyLocalization(_localization);
        _securityCard.ApplyLocalization(_localization);
    }

    public void ApplyTheme(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        _topCard.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        _topCard.BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Border);
        ApplyHeaderTheme(theme);
        _languageDropdown.RefreshState(theme);
        _systemCard.ApplyTheme(theme);
        _performanceCard.ApplyTheme(theme);
        _securityCard.ApplyTheme(theme);
    }

    private void ArrangeControlsGrid(bool stacked)
    {
        _controlsGrid.ColumnDefinitions = new ColumnDefinitions(stacked ? "*" : "*,*");
        _controlsGrid.RowDefinitions = new RowDefinitions(stacked ? "Auto,Auto" : "Auto");
        Grid.SetColumn(_langColumn, 0);
        Grid.SetRow(_langColumn, 0);
        Grid.SetColumn(_studioColumn, stacked ? 0 : 1);
        Grid.SetRow(_studioColumn, stacked ? 1 : 0);
    }

    private void ArrangeCategoriesGrid(bool stacked)
    {
        _categoriesGrid.ColumnDefinitions = new ColumnDefinitions(stacked ? "*" : "*,*,*");
        _categoriesGrid.RowDefinitions = new RowDefinitions(stacked ? "Auto,Auto,Auto" : "Auto");
        for (var i = 0; i < _categoriesGrid.Children.Count; i++)
        {
            Grid.SetColumn(_categoriesGrid.Children[i], stacked ? 0 : i);
            Grid.SetRow(_categoriesGrid.Children[i], stacked ? i : 0);
        }
    }

    private void ApplyHeaderTheme(ThemeDefinition theme)
    {
        var primaryText = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        var secondaryText = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        _settingsHeader.Foreground = primaryText;
        _settingsSubtitle.Foreground = secondaryText;
        _languageLabel.Foreground = primaryText;
        _languageDesc.Foreground = secondaryText;
        _studioLabel.Foreground = primaryText;
        _studioDesc.Foreground = secondaryText;
        _openStudioBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _paletteIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
    }

    private StackPanel BuildTopCardContent()
    {
        var headerStack = new StackPanel { Spacing = 4 };
        headerStack.Children.Add(_settingsHeader);
        headerStack.Children.Add(_settingsSubtitle);
        Grid.SetColumn(_langColumn, 0);
        Grid.SetColumn(_studioColumn, 1);
        _controlsGrid.Children.Add(_langColumn);
        _controlsGrid.Children.Add(_studioColumn);
        var root = new StackPanel { Spacing = 18 };
        root.Children.Add(headerStack);
        root.Children.Add(_controlsGrid);
        return root;
    }

    private StackPanel BuildLanguageColumn()
    {
        var stack = new StackPanel { Spacing = 8 };
        stack.Children.Add(_languageLabel);
        stack.Children.Add(_languageDesc);
        stack.Children.Add(_languageDropdown);
        return stack;
    }

    private StackPanel BuildStudioColumn()
    {
        var stack = new StackPanel { Spacing = 8 };
        stack.Children.Add(_studioLabel);
        stack.Children.Add(_studioDesc);
        stack.Children.Add(_openStudioBtn);
        return stack;
    }

    private Grid BuildCategoriesGrid()
    {
        Grid.SetColumn(_systemCard, 0);
        Grid.SetColumn(_performanceCard, 1);
        Grid.SetColumn(_securityCard, 2);
        _categoriesGrid.Children.Add(_systemCard);
        _categoriesGrid.Children.Add(_performanceCard);
        _categoriesGrid.Children.Add(_securityCard);
        return _categoriesGrid;
    }

    private static SettingsCategoryCard CreateSystemCard(UserPreferencesStore preferences) =>
        new(
            (LucideIconKind.Monitor, SettingsKeys.SectionSystem),
            new (LocaleKey, bool)[]
            {
                (SettingsKeys.SystemAutostart, true),
                (SettingsKeys.SystemMinimizeToTray, true),
                (SettingsKeys.SystemStartMinimized, false),
                (SettingsKeys.SystemPreventSleep, true)
            },
            preferences);

    private static SettingsCategoryCard CreatePerformanceCard(UserPreferencesStore preferences) =>
        new(
            (LucideIconKind.Activity, SettingsKeys.SectionPerformance),
            new (LocaleKey, bool)[]
            {
                (SettingsKeys.SessionHardwareAccel, true),
                (SettingsKeys.SessionAdaptiveBitrate, true),
                (SettingsKeys.ThumbnailsEnabled, true),
                (SettingsKeys.SessionHighFps, false)
            },
            preferences);

    private static SettingsCategoryCard CreateSecurityCard(UserPreferencesStore preferences) =>
        new(
            (LucideIconKind.Shield, SettingsKeys.SectionSecurity),
            new (LocaleKey, bool)[]
            {
                (SettingsKeys.SecurityRequireConsent, true),
                (SettingsKeys.SecurityRequirePairingCode, true),
                (SettingsKeys.SecurityTrustedPasswordless, true),
                (SettingsKeys.SecurityRotatePassword, true),
                (SettingsKeys.SecurityLockOnEnd, false),
                (SettingsKeys.SecurityAuditLog, true)
            },
            preferences);
}

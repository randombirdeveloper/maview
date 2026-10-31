using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Controls;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Domain;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Theming.Abstractions;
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
    private readonly Border _topCard = new()
    {
        CornerRadius = new CornerRadius(12),
        Padding = new Thickness(22),
        BorderThickness = new Thickness(1)
    };

    private readonly TextBlock _settingsHeader = new() { FontSize = 18, FontWeight = FontWeight.Bold };
    private readonly TextBlock _settingsSubtitle = new() { FontSize = 13 };
    private readonly TextBlock _languageLabel = new() { FontSize = 14, FontWeight = FontWeight.SemiBold };
    private readonly TextBlock _languageDesc = new() { FontSize = 12, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _studioLabel = new() { FontSize = 14, FontWeight = FontWeight.SemiBold };
    private readonly TextBlock _studioDesc = new() { FontSize = 12, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _studioBtnText = new() { FontSize = 13.5, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center };
    private readonly Button _openStudioBtn = new() { Padding = new Thickness(16, 10), CornerRadius = new CornerRadius(10) };
    private readonly PathIcon _paletteIcon;
    private readonly Border _livePrimaryDot = new() { Width = 14, Height = 14, CornerRadius = new CornerRadius(7), VerticalAlignment = VerticalAlignment.Center };
    private readonly Border _liveHoverDot = new() { Width = 14, Height = 14, CornerRadius = new CornerRadius(7), VerticalAlignment = VerticalAlignment.Center };

    public AppearanceWorkspacePanel(
        ILocalizationService localization,
        IThemeService themeService,
        Action onChanged,
        Action onOpenStudio)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(themeService);
        ArgumentNullException.ThrowIfNull(onChanged);
        ArgumentNullException.ThrowIfNull(onOpenStudio);
        _localization = localization;
        _paletteIcon = VectorIconFactory.Create(LucideIconKind.Palette, 17, Brushes.White);
        _languageDropdown = new LanguageDropdownControl(localization, themeService, onChanged);
        _openStudioBtn.Content = BuildStudioButtonContent();
        _openStudioBtn.Click += (_, _) => onOpenStudio();
        _systemCard = CreateSystemCard();
        _performanceCard = CreatePerformanceCard();
        _securityCard = CreateSecurityCard();
        Spacing = 18;
        _topCard.Child = BuildTopCardContent();
        Children.Add(_topCard);
        Children.Add(BuildCategoriesGrid());
    }

    public void ApplyLocalization()
    {
        _settingsHeader.Text = _localization[SettingsKeys.Title];
        _settingsSubtitle.Text = _localization[SettingsKeys.Subtitle];
        _languageLabel.Text = _localization[SettingsKeys.LanguageLabel];
        _languageDesc.Text = _localization[SettingsKeys.LanguageDesc];
        _studioLabel.Text = _localization[SettingsKeys.ThemeStudioTitle];
        _studioDesc.Text = _localization[SettingsKeys.ThemeStudioSubtitle];
        _studioBtnText.Text = _localization[SettingsKeys.ThemeStudioButton];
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
        _studioBtnText.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
        _paletteIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
        _livePrimaryDot.Background = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
        _liveHoverDot.Background = ThemeBrushMap.Resolve(theme, ThemeToken.PrimaryHover);
    }

    private StackPanel BuildTopCardContent()
    {
        var headerStack = new StackPanel { Spacing = 4 };
        headerStack.Children.Add(_settingsHeader);
        headerStack.Children.Add(_settingsSubtitle);
        var controlsGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 24 };
        var langColumn = BuildLanguageColumn();
        var studioColumn = BuildStudioColumn();
        Grid.SetColumn(langColumn, 0);
        Grid.SetColumn(studioColumn, 1);
        controlsGrid.Children.Add(langColumn);
        controlsGrid.Children.Add(studioColumn);
        var root = new StackPanel { Spacing = 18 };
        root.Children.Add(headerStack);
        root.Children.Add(controlsGrid);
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

    private StackPanel BuildStudioButtonContent()
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(_paletteIcon);
        row.Children.Add(_studioBtnText);
        row.Children.Add(_livePrimaryDot);
        row.Children.Add(_liveHoverDot);
        return row;
    }

    private Grid BuildCategoriesGrid()
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*"), ColumnSpacing = 16 };
        Grid.SetColumn(_systemCard, 0);
        Grid.SetColumn(_performanceCard, 1);
        Grid.SetColumn(_securityCard, 2);
        grid.Children.Add(_systemCard);
        grid.Children.Add(_performanceCard);
        grid.Children.Add(_securityCard);
        return grid;
    }

    private static SettingsCategoryCard CreateSystemCard() =>
        new(
            LucideIconKind.Monitor,
            SettingsKeys.SectionSystem,
            new (LocaleKey, bool)[]
            {
                (SettingsKeys.SystemAutostart, true),
                (SettingsKeys.SystemMinimizeToTray, true),
                (SettingsKeys.SystemStartMinimized, false),
                (SettingsKeys.SystemPreventSleep, true)
            });

    private static SettingsCategoryCard CreatePerformanceCard() =>
        new(
            LucideIconKind.Activity,
            SettingsKeys.SectionPerformance,
            new (LocaleKey, bool)[]
            {
                (SettingsKeys.SessionHardwareAccel, true),
                (SettingsKeys.SessionAdaptiveBitrate, true),
                (SettingsKeys.ThumbnailsEnabled, true),
                (SettingsKeys.SessionHighFps, false)
            });

    private static SettingsCategoryCard CreateSecurityCard() =>
        new(
            LucideIconKind.Shield,
            SettingsKeys.SectionSecurity,
            new (LocaleKey, bool)[]
            {
                (SettingsKeys.SecurityRequireConsent, true),
                (SettingsKeys.SecurityRotatePassword, false),
                (SettingsKeys.SecurityLockOnEnd, false),
                (SettingsKeys.SecurityAuditLog, true)
            });
}

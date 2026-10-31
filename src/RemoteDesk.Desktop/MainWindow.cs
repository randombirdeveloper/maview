using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop;

internal sealed class MainWindow : Window
{
    private readonly ILocalizationService _localization;
    private readonly IThemeService _themeService;
    private readonly Border _cardBorder = new() { CornerRadius = new CornerRadius(8), Padding = new Thickness(20), BorderThickness = new Thickness(1) };
    private readonly TextBlock _headerTitle = new() { FontSize = 24, FontWeight = FontWeight.Bold };
    private readonly TextBlock _settingsHeader = new() { FontSize = 18, FontWeight = FontWeight.SemiBold };
    private readonly TextBlock _languageLabel = new() { FontSize = 14 };
    private readonly TextBlock _schemeLabel = new() { FontSize = 14 };
    private readonly TextBlock _paletteLabel = new() { FontSize = 14 };
    private readonly TextBlock _sessionsHeader = new() { FontSize = 18, FontWeight = FontWeight.SemiBold };
    private readonly TextBlock _sessionsEmpty = new() { FontSize = 14 };
    private readonly Button _connectButton = new() { Padding = new Thickness(16, 8) };

    public MainWindow(ILocalizationService localization, IThemeService themeService)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(themeService);
        _localization = localization;
        _themeService = themeService;
        Width = 860;
        Height = 560;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Content = BuildLayout();
        ApplyLocalization();
        ApplyTheme();
    }

    private ScrollViewer BuildLayout()
    {
        var rootStack = new StackPanel { Spacing = 16, Margin = new Thickness(24) };
        rootStack.Children.Add(_headerTitle);
        rootStack.Children.Add(_connectButton);
        _cardBorder.Child = BuildCardContent();
        rootStack.Children.Add(_cardBorder);
        return new ScrollViewer { Content = rootStack };
    }

    private StackPanel BuildCardContent()
    {
        var stack = new StackPanel { Spacing = 12 };
        stack.Children.Add(_settingsHeader);
        stack.Children.Add(_languageLabel);
        stack.Children.Add(BuildLanguageButtons());
        stack.Children.Add(_schemeLabel);
        stack.Children.Add(BuildSchemeButtons());
        stack.Children.Add(_paletteLabel);
        stack.Children.Add(BuildPaletteButtons());
        stack.Children.Add(_sessionsHeader);
        stack.Children.Add(_sessionsEmpty);
        return stack;
    }

    private StackPanel BuildLanguageButtons()
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        foreach (var meta in _localization.AvailableLanguages)
        {
            var code = meta.Code;
            var btn = new Button { Content = meta.NativeName, Padding = new Thickness(12, 6) };
            btn.Click += (_, _) => SelectLanguage(code);
            panel.Children.Add(btn);
        }

        return panel;
    }

    private StackPanel BuildSchemeButtons()
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        foreach (var scheme in _themeService.AvailableSchemes)
        {
            var captured = scheme;
            var btn = new Button { Content = scheme.ToString(), Padding = new Thickness(12, 6) };
            btn.Click += (_, _) => SelectScheme(captured);
            panel.Children.Add(btn);
        }

        return panel;
    }

    private StackPanel BuildPaletteButtons()
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        foreach (var palette in _themeService.AvailablePalettes)
        {
            var captured = palette;
            var btn = new Button { Content = palette.ToString(), Padding = new Thickness(12, 6) };
            btn.Click += (_, _) => SelectPalette(captured);
            panel.Children.Add(btn);
        }

        return panel;
    }

    private void SelectLanguage(string languageCode)
    {
        _localization.SwitchLanguage(languageCode);
        ApplyLocalization();
    }

    private void SelectScheme(SchemeId scheme)
    {
        _themeService.Apply(scheme, _themeService.CurrentTheme.Palette);
        ApplyTheme();
    }

    private void SelectPalette(PaletteId palette)
    {
        _themeService.Apply(_themeService.CurrentTheme.Scheme, palette);
        ApplyTheme();
    }

    private void ApplyLocalization()
    {
        Title = _localization[CommonKeys.AppTitle];
        _headerTitle.Text = _localization[CommonKeys.AppTitle];
        _connectButton.Content = _localization[CommonKeys.ActionConnect];
        _settingsHeader.Text = _localization[SettingsKeys.Title];
        _languageLabel.Text = _localization[SettingsKeys.LanguageLabel];
        _schemeLabel.Text = _localization[SettingsKeys.ThemeSchemeLabel];
        _paletteLabel.Text = _localization[SettingsKeys.ThemePaletteLabel];
        _sessionsHeader.Text = _localization[SessionKeys.ListTitle];
        _sessionsEmpty.Text = _localization[SessionKeys.ListEmpty];
    }

    private void ApplyTheme()
    {
        var theme = _themeService.CurrentTheme;
        Background = ThemeBrushMap.Resolve(theme, ThemeToken.Background);
        _cardBorder.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        _cardBorder.BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Border);
        var textPrimary = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        var textSecondary = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        ApplyTextBrushes(textPrimary, textSecondary);
        _connectButton.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _connectButton.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
    }

    private void ApplyTextBrushes(IBrush primary, IBrush secondary)
    {
        _headerTitle.Foreground = primary;
        _settingsHeader.Foreground = primary;
        _sessionsHeader.Foreground = primary;
        _languageLabel.Foreground = secondary;
        _schemeLabel.Foreground = secondary;
        _paletteLabel.Foreground = secondary;
        _sessionsEmpty.Foreground = secondary;
    }
}

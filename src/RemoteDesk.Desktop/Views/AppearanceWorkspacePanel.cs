using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Controls;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Views;

internal sealed class AppearanceWorkspacePanel : Border
{
    private readonly ILocalizationService _localization;
    private readonly IThemeService _themeService;
    private readonly Action _onChanged;
    private readonly TextBlock _settingsHeader = new() { FontSize = 18, FontWeight = FontWeight.Bold };
    private readonly TextBlock _languageLabel = new() { FontSize = 14, FontWeight = FontWeight.SemiBold };
    private readonly TextBlock _schemeLabel = new() { FontSize = 14, FontWeight = FontWeight.SemiBold };
    private readonly TextBlock _paletteLabel = new() { FontSize = 14, FontWeight = FontWeight.SemiBold };
    private readonly StyledCheckBox _thumbsToggle = new(initialChecked: true);

    public AppearanceWorkspacePanel(
        ILocalizationService localization,
        IThemeService themeService,
        Action onChanged)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(themeService);
        ArgumentNullException.ThrowIfNull(onChanged);
        _localization = localization;
        _themeService = themeService;
        _onChanged = onChanged;
        CornerRadius = new CornerRadius(12);
        Padding = new Thickness(22);
        BorderThickness = new Thickness(1);
        Child = BuildStack();
    }

    public void ApplyLocalization()
    {
        _settingsHeader.Text = _localization[SettingsKeys.Title];
        _languageLabel.Text = _localization[SettingsKeys.LanguageLabel];
        _schemeLabel.Text = _localization[SettingsKeys.ThemeSchemeLabel];
        _paletteLabel.Text = _localization[SettingsKeys.ThemePaletteLabel];
        _thumbsToggle.SetLabel(_localization[SettingsKeys.ThumbnailsEnabled]);
    }

    public void ApplyTheme(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Border);
        var primary = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        var secondary = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        _settingsHeader.Foreground = primary;
        _languageLabel.Foreground = secondary;
        _schemeLabel.Foreground = secondary;
        _paletteLabel.Foreground = secondary;
        _thumbsToggle.ApplyTheme(theme);
    }

    private StackPanel BuildStack()
    {
        var stack = new StackPanel { Spacing = 14 };
        stack.Children.Add(_settingsHeader);
        stack.Children.Add(_languageLabel);
        stack.Children.Add(BuildLanguageButtons());
        stack.Children.Add(_schemeLabel);
        stack.Children.Add(BuildSchemeButtons());
        stack.Children.Add(_paletteLabel);
        stack.Children.Add(BuildPaletteButtons());
        stack.Children.Add(_thumbsToggle);
        return stack;
    }

    private StackPanel BuildLanguageButtons()
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        foreach (var meta in _localization.AvailableLanguages)
        {
            var code = meta.Code;
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            row.Children.Add(VectorIconFactory.Create(LucideIconKind.Globe, 15, Brushes.Gray));
            row.Children.Add(new TextBlock { Text = meta.NativeName, VerticalAlignment = VerticalAlignment.Center });
            var btn = new Button { Content = row, Padding = new Thickness(14, 8), CornerRadius = new CornerRadius(8) };
            btn.Click += (_, _) => SelectLanguage(code);
            panel.Children.Add(btn);
        }

        return panel;
    }

    private StackPanel BuildSchemeButtons()
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        foreach (var scheme in _themeService.AvailableSchemes)
        {
            var captured = scheme;
            var btn = new Button { Content = scheme.ToString(), Padding = new Thickness(14, 8), CornerRadius = new CornerRadius(8) };
            btn.Click += (_, _) => SelectScheme(captured);
            panel.Children.Add(btn);
        }

        return panel;
    }

    private StackPanel BuildPaletteButtons()
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        foreach (var palette in _themeService.AvailablePalettes)
        {
            var captured = palette;
            var btn = new Button { Content = palette.ToString(), Padding = new Thickness(14, 8), CornerRadius = new CornerRadius(8) };
            btn.Click += (_, _) => SelectPalette(captured);
            panel.Children.Add(btn);
        }

        return panel;
    }

    private void SelectLanguage(string code)
    {
        _localization.SwitchLanguage(code);
        _onChanged();
    }

    private void SelectScheme(SchemeId scheme)
    {
        _themeService.Apply(scheme, _themeService.CurrentTheme.Palette);
        _onChanged();
    }

    private void SelectPalette(PaletteId palette)
    {
        _themeService.Apply(_themeService.CurrentTheme.Scheme, palette);
        _onChanged();
    }
}

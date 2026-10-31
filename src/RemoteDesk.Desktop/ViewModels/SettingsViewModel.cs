using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Composition;

namespace RemoteDesk.Desktop.ViewModels;

internal sealed class SettingsViewModel : ViewModelBase
{
    private readonly ILocalizationService _localization;
    private readonly IThemeService _themeService;

    public SettingsViewModel(ILocalizationService localization, IThemeService themeService)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(themeService);
        _localization = localization;
        _themeService = themeService;
        SubscribeLocale(localization, _ => OnPropertyChanged(nameof(Title)));
        SubscribeTheme(themeService, _ => OnPropertyChanged(nameof(CurrentTheme)));
    }

    public string Title => _localization[SettingsKeys.Title];

    public string CurrentLanguage => _localization.CurrentLanguage;

    public ThemeDefinition CurrentTheme => _themeService.CurrentTheme;

    public void SelectLanguage(string languageCode)
    {
        ThrowIfDisposed();
        _localization.SwitchLanguage(languageCode);
    }

    public void SelectTheme(SchemeId scheme, PaletteId palette)
    {
        ThrowIfDisposed();
        _themeService.Apply(scheme, palette);
    }
}

using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Runtime;

namespace RemoteDesk.Theming.Abstractions;

public interface IThemeService
{
    ThemeDefinition CurrentTheme { get; }

    IReadOnlyList<SchemeId> AvailableSchemes { get; }

    IReadOnlyList<PaletteId> AvailablePalettes { get; }

    IDisposable Subscribe(Action<ThemeChangedEvent> listener);

    void Apply(SchemeId schemeId, PaletteId paletteId);

    ThemeDefinition Preview(SchemeId schemeId, PaletteId paletteId);

    void RegisterPalette(IPrimaryPalette palette);

    void UnregisterPalette(PaletteId paletteId);
}

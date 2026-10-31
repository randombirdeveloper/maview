using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Composition;

namespace RemoteDesk.Theming.Runtime;

internal sealed class ThemeService : IThemeService
{
    private readonly Dictionary<SchemeId, Func<IBackgroundScheme>> _schemeFactories;
    private readonly Dictionary<PaletteId, Func<IPrimaryPalette>> _paletteFactories;
    private readonly IThemeStore _store;
    private readonly List<Action<ThemeChangedEvent>> _listeners = [];

    public ThemeService(
        IEnumerable<Func<IBackgroundScheme>> schemeFactories,
        IEnumerable<Func<IPrimaryPalette>> paletteFactories,
        IThemeStore store)
    {
        _store = store;
        _schemeFactories = BuildSchemeMap(schemeFactories);
        _paletteFactories = BuildPaletteMap(paletteFactories);
        var saved = _store.TryLoad() ?? new ThemeSelection(SchemeId.DarkGray, PaletteId.Red);
        CurrentTheme = ComposeTheme(saved.Scheme, saved.Palette);
    }

    public ThemeDefinition CurrentTheme { get; private set; }

    public IReadOnlyList<SchemeId> AvailableSchemes => [.. _schemeFactories.Keys];

    public IReadOnlyList<PaletteId> AvailablePalettes => [.. _paletteFactories.Keys];

    public IDisposable Subscribe(Action<ThemeChangedEvent> listener)
    {
        ArgumentNullException.ThrowIfNull(listener);
        _listeners.Add(listener);
        return new ThemeSubscription(() => _listeners.Remove(listener));
    }

    public void Apply(SchemeId schemeId, PaletteId paletteId)
    {
        if (CurrentTheme.Scheme == schemeId && CurrentTheme.Palette == paletteId)
        {
            return;
        }

        CurrentTheme = ComposeTheme(schemeId, paletteId);
        _store.Save(new ThemeSelection(schemeId, paletteId));
        NotifyListeners(new ThemeChangedEvent(CurrentTheme));
    }

    public ThemeDefinition Preview(SchemeId schemeId, PaletteId paletteId) =>
        ComposeTheme(schemeId, paletteId);

    public void RegisterPalette(IPrimaryPalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        _paletteFactories[palette.Id] = () => palette;
    }

    public void UnregisterPalette(PaletteId paletteId)
    {
        _paletteFactories.Remove(paletteId);
        if (CurrentTheme.Palette == paletteId)
        {
            Apply(CurrentTheme.Scheme, PaletteId.Red);
        }
    }

    private ThemeDefinition ComposeTheme(SchemeId schemeId, PaletteId paletteId)
    {
        var schemeFactory = _schemeFactories.GetValueOrDefault(schemeId) ?? _schemeFactories[SchemeId.DarkGray];
        var paletteFactory = _paletteFactories.GetValueOrDefault(paletteId) ?? _paletteFactories[PaletteId.Red];
        return ThemeComposer.Compose(schemeFactory(), paletteFactory());
    }

    private void NotifyListeners(ThemeChangedEvent changeEvent)
    {
        foreach (var listener in _listeners.ToArray())
        {
            listener(changeEvent);
        }
    }

    private static Dictionary<SchemeId, Func<IBackgroundScheme>> BuildSchemeMap(
        IEnumerable<Func<IBackgroundScheme>> factories)
    {
        var map = new Dictionary<SchemeId, Func<IBackgroundScheme>>();
        foreach (var factory in factories)
        {
            var id = factory().Id;
            map[id] = factory;
        }

        return map;
    }

    private static Dictionary<PaletteId, Func<IPrimaryPalette>> BuildPaletteMap(
        IEnumerable<Func<IPrimaryPalette>> factories)
    {
        var map = new Dictionary<PaletteId, Func<IPrimaryPalette>>();
        foreach (var factory in factories)
        {
            var id = factory().Id;
            map[id] = factory;
        }

        return map;
    }
}

using System.Collections.Frozen;
using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Theming.Composition;

public sealed class ThemeDefinition
{
    private readonly FrozenDictionary<ThemeToken, ThemeColor> _tokens;

    public ThemeDefinition(
        SchemeId scheme,
        PaletteId palette,
        IReadOnlyDictionary<ThemeToken, ThemeColor> tokens)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        Scheme = scheme;
        Palette = palette;
        _tokens = tokens.ToFrozenDictionary();
    }

    public SchemeId Scheme { get; }

    public PaletteId Palette { get; }

    public IReadOnlyDictionary<ThemeToken, ThemeColor> Tokens => _tokens;

    public ThemeColor GetColor(ThemeToken token) => _tokens[token];
}

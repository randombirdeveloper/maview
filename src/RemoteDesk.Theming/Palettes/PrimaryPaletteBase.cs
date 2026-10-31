using System.Collections.Frozen;
using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Theming.Palettes;

public abstract class PrimaryPaletteBase : IPrimaryPalette
{
    public abstract PaletteId Id { get; }

    protected abstract PaletteColorSet Colors { get; }

    public IReadOnlyDictionary<ThemeToken, ThemeColor> ResolveTokens()
    {
        var set = Colors;
        var map = new Dictionary<ThemeToken, ThemeColor>
        {
            [ThemeToken.Primary] = set.Primary,
            [ThemeToken.PrimaryHover] = set.PrimaryHover,
            [ThemeToken.PrimaryPressed] = set.PrimaryPressed,
            [ThemeToken.PrimarySubtle] = set.PrimarySubtle,
            [ThemeToken.OnPrimary] = set.OnPrimary
        };
        return map.ToFrozenDictionary();
    }
}

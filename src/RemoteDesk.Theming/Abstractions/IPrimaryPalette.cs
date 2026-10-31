using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Theming.Abstractions;

public interface IPrimaryPalette
{
    PaletteId Id { get; }

    IReadOnlyDictionary<ThemeToken, ThemeColor> ResolveTokens();
}

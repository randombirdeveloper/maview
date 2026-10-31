using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Theming.Palettes;

internal sealed class RedPalette : PrimaryPaletteBase
{
    public override PaletteId Id => PaletteId.Red;

    protected override PaletteColorSet Colors => new(
        Primary: ThemeColor.FromHex("#C92A2A"),
        PrimaryHover: ThemeColor.FromHex("#E03131"),
        PrimaryPressed: ThemeColor.FromHex("#A61E1E"),
        PrimarySubtle: ThemeColor.FromHex("#4A1D1D"),
        OnPrimary: ThemeColor.FromHex("#FFFFFF"));
}

using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Theming.Palettes;

internal sealed class GreenPalette : PrimaryPaletteBase
{
    public override PaletteId Id => PaletteId.Green;

    protected override PaletteColorSet Colors => new(
        Primary: ThemeColor.FromHex("#1E6F30"),
        PrimaryHover: ThemeColor.FromHex("#2B8A3E"),
        PrimaryPressed: ThemeColor.FromHex("#165223"),
        PrimarySubtle: ThemeColor.FromHex("#1B3B22"),
        OnPrimary: ThemeColor.FromHex("#FFFFFF"));
}

using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Theming.Palettes;

internal sealed class YellowPalette : PrimaryPaletteBase
{
    public override PaletteId Id => PaletteId.Yellow;

    protected override PaletteColorSet Colors => new(
        Primary: ThemeColor.FromHex("#F59F00"),
        PrimaryHover: ThemeColor.FromHex("#FAB005"),
        PrimaryPressed: ThemeColor.FromHex("#E67700"),
        PrimarySubtle: ThemeColor.FromHex("#4D3812"),
        OnPrimary: ThemeColor.FromHex("#141517"));
}

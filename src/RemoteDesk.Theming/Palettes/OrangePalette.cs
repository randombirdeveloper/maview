using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Theming.Palettes;

internal sealed class OrangePalette : PrimaryPaletteBase
{
    public override PaletteId Id => PaletteId.Orange;

    protected override PaletteColorSet Colors => new(
        Primary: ThemeColor.FromHex("#AF3E00"),
        PrimaryHover: ThemeColor.FromHex("#D9480F"),
        PrimaryPressed: ThemeColor.FromHex("#8F3200"),
        PrimarySubtle: ThemeColor.FromHex("#4A2512"),
        OnPrimary: ThemeColor.FromHex("#FFFFFF"));
}

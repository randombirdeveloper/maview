using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Theming.Palettes;

internal sealed class BluePalette : PrimaryPaletteBase
{
    public override PaletteId Id => PaletteId.Blue;

    protected override PaletteColorSet Colors => new(
        Primary: ThemeColor.FromHex("#1864AB"),
        PrimaryHover: ThemeColor.FromHex("#1971C2"),
        PrimaryPressed: ThemeColor.FromHex("#124B80"),
        PrimarySubtle: ThemeColor.FromHex("#1A344D"),
        OnPrimary: ThemeColor.FromHex("#FFFFFF"));
}

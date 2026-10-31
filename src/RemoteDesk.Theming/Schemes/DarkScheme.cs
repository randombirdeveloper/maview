using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Theming.Schemes;

internal sealed class DarkScheme : BackgroundSchemeBase
{
    public override SchemeId Id => SchemeId.Dark;

    protected override SchemeColorSet Colors => new(
        Background: ThemeColor.FromHex("#101113"),
        Surface: ThemeColor.FromHex("#141517"),
        SurfaceElevated: ThemeColor.FromHex("#1A1B1E"),
        Border: ThemeColor.FromHex("#2C2E33"),
        TextPrimary: ThemeColor.FromHex("#F1F3F5"),
        TextSecondary: ThemeColor.FromHex("#A6A7AB"),
        TextDisabled: ThemeColor.FromHex("#5C5F66"));
}

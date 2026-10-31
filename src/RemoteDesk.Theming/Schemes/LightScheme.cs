using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Theming.Schemes;

internal sealed class LightScheme : BackgroundSchemeBase
{
    public override SchemeId Id => SchemeId.Light;

    protected override SchemeColorSet Colors => new(
        Background: ThemeColor.FromHex("#F8F9FA"),
        Surface: ThemeColor.FromHex("#FFFFFF"),
        SurfaceElevated: ThemeColor.FromHex("#F1F3F5"),
        Border: ThemeColor.FromHex("#CED4DA"),
        TextPrimary: ThemeColor.FromHex("#141517"),
        TextSecondary: ThemeColor.FromHex("#495057"),
        TextDisabled: ThemeColor.FromHex("#868E96"));
}

using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Theming.Schemes;

internal sealed class GrayScheme : BackgroundSchemeBase
{
    public override SchemeId Id => SchemeId.Gray;

    protected override SchemeColorSet Colors => new(
        Background: ThemeColor.FromHex("#2E3035"),
        Surface: ThemeColor.FromHex("#36393F"),
        SurfaceElevated: ThemeColor.FromHex("#3E4147"),
        Border: ThemeColor.FromHex("#4F545C"),
        TextPrimary: ThemeColor.FromHex("#F8F9FA"),
        TextSecondary: ThemeColor.FromHex("#C8CCD1"),
        TextDisabled: ThemeColor.FromHex("#72767D"));
}

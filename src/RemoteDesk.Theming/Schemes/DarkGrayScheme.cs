using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Theming.Schemes;

internal sealed class DarkGrayScheme : BackgroundSchemeBase
{
    public override SchemeId Id => SchemeId.DarkGray;

    protected override SchemeColorSet Colors => new(
        Background: ThemeColor.FromHex("#1E1F22"),
        Surface: ThemeColor.FromHex("#2A2B2F"),
        SurfaceElevated: ThemeColor.FromHex("#34363B"),
        Border: ThemeColor.FromHex("#44464C"),
        TextPrimary: ThemeColor.FromHex("#ECEDEF"),
        TextSecondary: ThemeColor.FromHex("#A9ACB3"),
        TextDisabled: ThemeColor.FromHex("#6B6E75"));
}

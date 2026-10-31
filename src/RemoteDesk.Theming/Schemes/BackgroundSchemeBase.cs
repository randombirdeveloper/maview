using System.Collections.Frozen;
using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Theming.Schemes;

public abstract class BackgroundSchemeBase : IBackgroundScheme
{
    private static readonly ThemeColor SuccessColor = ThemeColor.FromHex("#2B8A3E");
    private static readonly ThemeColor WarningColor = ThemeColor.FromHex("#E67700");
    private static readonly ThemeColor DangerColor = ThemeColor.FromHex("#C92A2A");
    private static readonly ThemeColor InfoColor = ThemeColor.FromHex("#1971C2");
    private static readonly ThemeColor IndicatorColor = ThemeColor.FromHex("#D9480F");

    public abstract SchemeId Id { get; }

    protected abstract SchemeColorSet Colors { get; }

    public IReadOnlyDictionary<ThemeToken, ThemeColor> ResolveTokens()
    {
        var set = Colors;
        var map = new Dictionary<ThemeToken, ThemeColor>
        {
            [ThemeToken.Background] = set.Background,
            [ThemeToken.Surface] = set.Surface,
            [ThemeToken.SurfaceElevated] = set.SurfaceElevated,
            [ThemeToken.Border] = set.Border,
            [ThemeToken.TextPrimary] = set.TextPrimary,
            [ThemeToken.TextSecondary] = set.TextSecondary,
            [ThemeToken.TextDisabled] = set.TextDisabled,
            [ThemeToken.Success] = SuccessColor,
            [ThemeToken.Warning] = WarningColor,
            [ThemeToken.Danger] = DangerColor,
            [ThemeToken.Info] = InfoColor,
            [ThemeToken.SessionActiveIndicator] = IndicatorColor
        };
        return map.ToFrozenDictionary();
    }
}

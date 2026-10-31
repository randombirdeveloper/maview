using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Theming.Composition;

internal sealed class ContrastValidator
{
    public const double MinimumTextContrastRatio = 4.5;

    public static double CalculateContrastRatio(ThemeColor foreground, ThemeColor background)
    {
        var l1 = foreground.RelativeLuminance();
        var l2 = background.RelativeLuminance();
        var lighter = Math.Max(l1, l2);
        var darker = Math.Min(l1, l2);
        return (lighter + 0.05) / (darker + 0.05);
    }

    public static void Validate(ThemeDefinition definition)
    {
        EnsureTextContrast(definition, ThemeToken.TextPrimary, ThemeToken.Background);
        EnsureTextContrast(definition, ThemeToken.TextPrimary, ThemeToken.Surface);
        EnsureTextContrast(definition, ThemeToken.TextPrimary, ThemeToken.SurfaceElevated);
        EnsureTextContrast(definition, ThemeToken.OnPrimary, ThemeToken.Primary);
    }

    private static void EnsureTextContrast(
        ThemeDefinition definition,
        ThemeToken foregroundToken,
        ThemeToken backgroundToken)
    {
        var fg = definition.GetColor(foregroundToken);
        var bg = definition.GetColor(backgroundToken);
        var ratio = CalculateContrastRatio(fg, bg);
        if (ratio < MinimumTextContrastRatio)
        {
            throw new InvalidOperationException(
                $"Theme {definition.Scheme}/{definition.Palette} failed contrast check for {foregroundToken} on {backgroundToken}: {ratio:F2}");
        }
    }
}

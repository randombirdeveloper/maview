using Avalonia.Media;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop;

internal static class ThemeBrushMap
{
    public static IBrush Resolve(ThemeDefinition theme, ThemeToken token) =>
        ResolveTranslucent(theme, token, 255);

    public static IBrush ResolveTranslucent(ThemeDefinition theme, ThemeToken token, byte alpha)
    {
        ArgumentNullException.ThrowIfNull(theme);
        var color = theme.GetColor(token);
        return new SolidColorBrush(new Color(alpha, color.Red, color.Green, color.Blue));
    }
}

using Avalonia.Media;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop;

internal static class ThemeBrushMap
{
    public static IBrush Resolve(ThemeDefinition theme, ThemeToken token)
    {
        ArgumentNullException.ThrowIfNull(theme);
        var color = theme.GetColor(token);
        return new SolidColorBrush(new Color(255, color.Red, color.Green, color.Blue));
    }
}

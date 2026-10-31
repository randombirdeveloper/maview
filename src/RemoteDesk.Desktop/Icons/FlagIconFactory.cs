using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Icons;

internal static class FlagIconFactory
{
    private static readonly Dictionary<string, Func<IThemeService, Border>> Builders =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["tr"] = BuildTurkishFlag,
            ["en"] = BuildEnglishFlag
        };

    public static Border Create(string flagKey, IThemeService themeService)
    {
        ArgumentNullException.ThrowIfNull(flagKey);
        ArgumentNullException.ThrowIfNull(themeService);
        return Builders.TryGetValue(flagKey, out var builder)
            ? builder(themeService)
            : BuildEnglishFlag(themeService);
    }

    private static Border BuildTurkishFlag(IThemeService themeService)
    {
        var redTheme = themeService.Preview(SchemeId.Light, PaletteId.Red);
        var emblem = new PathIcon
        {
            Width = 14,
            Height = 12,
            Foreground = ThemeBrushMap.Resolve(redTheme, ThemeToken.OnPrimary),
            Data = StreamGeometry.Parse("M10 3 A6 6 0 1 0 10 15 A4.7 4.7 0 1 1 10 3 Z M14 9 L17 7.5 L15.8 10.5 L18 12.5 L15 12 L13.5 14.5 L13 11.5 L10.5 10.5 L13 9.5 Z")
        };
        return CreateFlagContainer(ThemeBrushMap.Resolve(redTheme, ThemeToken.Primary), emblem);
    }

    private static Border BuildEnglishFlag(IThemeService themeService)
    {
        var blueTheme = themeService.Preview(SchemeId.Light, PaletteId.Blue);
        var redTheme = themeService.Preview(SchemeId.Light, PaletteId.Red);
        var grid = new Grid();
        grid.Children.Add(CreateLayer("M0 0 L24 16 M24 0 L0 16 M12 0 V16 M0 8 H24", ThemeBrushMap.Resolve(blueTheme, ThemeToken.OnPrimary), 20, 14));
        grid.Children.Add(CreateLayer("M10 0 H14 V6 H24 V10 H14 V16 H10 V10 H0 V6 H10 Z", ThemeBrushMap.Resolve(redTheme, ThemeToken.Primary), 24, 16));
        return CreateFlagContainer(ThemeBrushMap.Resolve(blueTheme, ThemeToken.Primary), grid);
    }

    private static PathIcon CreateLayer(string pathData, IBrush brush, double width, double height) =>
        new()
        {
            Width = width,
            Height = height,
            Foreground = brush,
            Data = StreamGeometry.Parse(pathData)
        };

    private static Border CreateFlagContainer(IBrush background, Control child) =>
        new()
        {
            Width = 28,
            Height = 19,
            CornerRadius = new CornerRadius(4),
            ClipToBounds = true,
            Background = background,
            VerticalAlignment = VerticalAlignment.Center,
            Child = child
        };
}

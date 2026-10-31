using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Controls;

internal static class ThemeStudioPreviewBuilder
{
    public static Border CreateSchemeCard(ThemeDefinition preview, ThemeDefinition activeTheme, string title)
    {
        var isSelected = preview.Scheme == activeTheme.Scheme;
        var stack = new StackPanel { Spacing = 10 };
        stack.Children.Add(BuildMiniSchemePreview(preview));
        stack.Children.Add(BuildCardFooter(title, activeTheme, isSelected));
        return WrapSelectableCard(stack, activeTheme, isSelected);
    }

    public static Border CreatePaletteCard(ThemeDefinition preview, ThemeDefinition activeTheme, string title)
    {
        var isSelected = preview.Palette == activeTheme.Palette;
        var stack = new StackPanel { Spacing = 10 };
        stack.Children.Add(BuildPaletteSwatches(preview, isSelected));
        stack.Children.Add(new Border
        {
            Height = 6,
            CornerRadius = new CornerRadius(3),
            Background = ThemeBrushMap.Resolve(preview, ThemeToken.Primary)
        });
        stack.Children.Add(BuildCardFooter(title, activeTheme, isSelected));
        return WrapSelectableCard(stack, activeTheme, isSelected);
    }

    private static Border WrapSelectableCard(Control child, ThemeDefinition activeTheme, bool isSelected) =>
        new()
        {
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12),
            BorderThickness = new Thickness(isSelected ? 2 : 1),
            Background = ThemeBrushMap.Resolve(activeTheme, isSelected ? ThemeToken.PrimarySubtle : ThemeToken.Surface),
            BorderBrush = ThemeBrushMap.Resolve(activeTheme, isSelected ? ThemeToken.Primary : ThemeToken.Border),
            Cursor = new Cursor(StandardCursorType.Hand),
            Child = child
        };

    private static Border BuildMiniSchemePreview(ThemeDefinition preview)
    {
        var innerBar = new Border
        {
            Height = 8,
            Width = 42,
            CornerRadius = new CornerRadius(4),
            HorizontalAlignment = HorizontalAlignment.Left,
            Background = ThemeBrushMap.Resolve(preview, ThemeToken.Primary)
        };
        var innerCard = new Border
        {
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(8),
            BorderThickness = new Thickness(1),
            Background = ThemeBrushMap.Resolve(preview, ThemeToken.SurfaceElevated),
            BorderBrush = ThemeBrushMap.Resolve(preview, ThemeToken.Border),
            Child = innerBar
        };
        return WrapPreviewFrame(innerCard, preview);
    }

    private static Border WrapPreviewFrame(Control child, ThemeDefinition preview) =>
        new()
        {
            Height = 52,
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8),
            BorderThickness = new Thickness(1),
            Background = ThemeBrushMap.Resolve(preview, ThemeToken.Background),
            BorderBrush = ThemeBrushMap.Resolve(preview, ThemeToken.Border),
            Child = child
        };

    private static StackPanel BuildPaletteSwatches(ThemeDefinition preview, bool isSelected)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        var mainOrb = new Border
        {
            Width = 26,
            Height = 26,
            CornerRadius = new CornerRadius(13),
            Background = ThemeBrushMap.Resolve(preview, ThemeToken.Primary),
            Child = isSelected ? VectorIconFactory.Create(LucideIconKind.Check, 13, ThemeBrushMap.Resolve(preview, ThemeToken.OnPrimary)) : null
        };
        row.Children.Add(mainOrb);
        row.Children.Add(CreateOrb(18, ThemeBrushMap.Resolve(preview, ThemeToken.PrimaryHover)));
        row.Children.Add(CreateOrb(18, ThemeBrushMap.Resolve(preview, ThemeToken.PrimaryPressed)));
        return row;
    }

    private static Border CreateOrb(double size, IBrush brush) =>
        new()
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size / 2),
            Background = brush
        };

    private static Grid BuildCardFooter(string label, ThemeDefinition activeTheme, bool isSelected)
    {
        var text = new TextBlock
        {
            Text = label,
            FontSize = 12.5,
            TextWrapping = TextWrapping.Wrap,
            FontWeight = isSelected ? FontWeight.Bold : FontWeight.SemiBold,
            Foreground = ThemeBrushMap.Resolve(activeTheme, isSelected ? ThemeToken.Primary : ThemeToken.TextPrimary),
            VerticalAlignment = VerticalAlignment.Center
        };
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*") };
        Grid.SetColumn(text, 0);
        grid.Children.Add(text);
        return grid;
    }
}

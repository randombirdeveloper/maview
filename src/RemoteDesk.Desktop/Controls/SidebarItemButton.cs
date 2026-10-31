using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Controls;

internal sealed class SidebarItemButton : Border
{
    private readonly Border _activeBar = new()
    {
        Width = 4,
        Height = 20,
        CornerRadius = new CornerRadius(2),
        VerticalAlignment = VerticalAlignment.Center
    };

    private readonly PathIcon _icon;
    private readonly TextBlock _title = new()
    {
        FontSize = 14,
        FontWeight = FontWeight.Medium,
        VerticalAlignment = VerticalAlignment.Center
    };

    public SidebarItemButton(LucideIconKind iconKind, Action onSelected)
    {
        ArgumentNullException.ThrowIfNull(onSelected);
        _icon = VectorIconFactory.Create(iconKind, 18, Brushes.White);
        CornerRadius = new CornerRadius(8);
        Padding = new Thickness(12, 10);
        Cursor = new Cursor(StandardCursorType.Hand);
        Child = BuildRow();
        PointerPressed += (_, _) => onSelected();
    }

    public bool IsActive { get; set; }

    public void SetTitle(string text) => _title.Text = text;

    public void ApplyTheme(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        Background = IsActive
            ? ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle)
            : Brushes.Transparent;
        _activeBar.Background = IsActive
            ? ThemeBrushMap.Resolve(theme, ThemeToken.Primary)
            : Brushes.Transparent;
        var fgToken = IsActive ? ThemeToken.Primary : ThemeToken.TextSecondary;
        _icon.Foreground = ThemeBrushMap.Resolve(theme, fgToken);
        _title.Foreground = ThemeBrushMap.Resolve(
            theme,
            IsActive ? ThemeToken.TextPrimary : ThemeToken.TextSecondary);
    }

    private StackPanel BuildRow()
    {
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            VerticalAlignment = VerticalAlignment.Center
        };
        row.Children.Add(_activeBar);
        row.Children.Add(_icon);
        row.Children.Add(_title);
        return row;
    }
}

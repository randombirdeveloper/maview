using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Controls;

internal sealed class StyledTextInput : StackPanel
{
    private readonly TextBlock _label = new()
    {
        FontSize = 13,
        FontWeight = FontWeight.SemiBold
    };

    private readonly Border _inputShell = new()
    {
        CornerRadius = new CornerRadius(8),
        BorderThickness = new Thickness(1.5),
        Padding = new Thickness(12, 6)
    };

    private readonly PathIcon _leadingIcon;
    private readonly TextBox _textBox = new()
    {
        BorderThickness = new Thickness(0),
        Background = Brushes.Transparent,
        FontSize = 14,
        VerticalAlignment = VerticalAlignment.Center
    };

    public StyledTextInput(LucideIconKind iconKind, string initialValue)
    {
        Spacing = 6;
        _leadingIcon = VectorIconFactory.Create(iconKind, 16, Brushes.Gray);
        _textBox.Text = initialValue;
        _inputShell.Child = BuildInnerGrid();
        Children.Add(_label);
        Children.Add(_inputShell);
    }

    public string Text => _textBox.Text ?? string.Empty;

    public void ConfigureText(string labelText, string placeholderText)
    {
        _label.Text = labelText;
        _textBox.Watermark = placeholderText;
    }

    public void ApplyTheme(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        _label.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        _inputShell.Background = ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated);
        _inputShell.BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Border);
        _leadingIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _textBox.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
    }

    private Grid BuildInnerGrid()
    {
        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*"),
            ColumnSpacing = 10
        };
        Grid.SetColumn(_leadingIcon, 0);
        Grid.SetColumn(_textBox, 1);
        grid.Children.Add(_leadingIcon);
        grid.Children.Add(_textBox);
        return grid;
    }
}

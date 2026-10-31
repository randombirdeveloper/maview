using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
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
        FontSize = 12.5,
        FontWeight = FontWeight.Bold,
        TextWrapping = TextWrapping.Wrap
    };

    private readonly Border _inputShell = new()
    {
        CornerRadius = new CornerRadius(10),
        BorderThickness = new Thickness(1.5),
        Padding = new Thickness(12, 7)
    };

    private readonly PathIcon _leadingIcon;
    private readonly TextBox _textBox = new()
    {
        BorderThickness = new Thickness(0),
        Background = Brushes.Transparent,
        FontSize = 14,
        FontWeight = FontWeight.Medium,
        VerticalAlignment = VerticalAlignment.Center
    };

    private ThemeDefinition? _currentTheme;
    private bool _isFocused;

    public StyledTextInput(LucideIconKind iconKind, string initialValue)
    {
        Spacing = 6;
        _leadingIcon = VectorIconFactory.Create(iconKind, 16, Brushes.Gray);
        _textBox.Text = initialValue;
        _textBox.GotFocus += (_, _) => UpdateFocusState(true);
        _textBox.LostFocus += (_, _) => UpdateFocusState(false);
        _textBox.KeyDown += OnTextBoxKeyDown;
        _textBox.TextChanged += (_, _) => TextChanged?.Invoke(Text);
        _inputShell.Child = BuildInnerGrid();
        Children.Add(_label);
        Children.Add(_inputShell);
    }

    public string Text => _textBox.Text ?? string.Empty;

    public Action? Submitted { get; set; }

    public Action<string>? TextChanged { get; set; }

    public void SetText(string value) => _textBox.Text = value;

    public void ConfigureText(string labelText, string placeholderText)
    {
        _label.Text = labelText;
        _label.IsVisible = !string.IsNullOrWhiteSpace(labelText);
        _textBox.Watermark = placeholderText;
    }

    private void OnTextBoxKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            Submitted?.Invoke();
        }
    }

    public void ApplyTheme(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        _currentTheme = theme;
        _label.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        _inputShell.Background = ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated);
        _inputShell.BorderBrush = ThemeBrushMap.Resolve(
            theme,
            _isFocused ? ThemeToken.Primary : ThemeToken.Border);
        _leadingIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _textBox.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
    }

    private void UpdateFocusState(bool focused)
    {
        _isFocused = focused;
        if (_currentTheme is not null)
        {
            ApplyTheme(_currentTheme);
        }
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

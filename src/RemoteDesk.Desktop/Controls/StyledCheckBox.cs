using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Controls;

internal sealed class StyledCheckBox : Border
{
    private readonly Border _boxBorder = new()
    {
        Width = 22,
        Height = 22,
        CornerRadius = new CornerRadius(6),
        BorderThickness = new Thickness(1.5)
    };

    private readonly PathIcon _checkIcon;
    private readonly TextBlock _labelBlock = new()
    {
        FontSize = 13.5,
        FontWeight = FontWeight.Medium,
        TextWrapping = TextWrapping.Wrap,
        VerticalAlignment = VerticalAlignment.Center
    };

    private ThemeDefinition? _currentTheme;
    private bool _isHovered;

    public StyledCheckBox(bool initialChecked, Action<bool>? onChanged = null)
    {
        IsChecked = initialChecked;
        Changed = onChanged;
        _checkIcon = VectorIconFactory.Create(LucideIconKind.Check, 13, Brushes.White);
        _boxBorder.VerticalAlignment = VerticalAlignment.Center;
        _boxBorder.Child = _checkIcon;
        CornerRadius = new CornerRadius(10);
        Padding = new Thickness(12, 10);
        BorderThickness = new Thickness(1);
        Cursor = new Cursor(StandardCursorType.Hand);
        Child = BuildRow();
        PointerPressed += OnCardPointerPressed;
        PointerEntered += OnPointerEntered;
        PointerExited += OnPointerExited;
    }

    public bool IsChecked { get; private set; }

    public Action<bool>? Changed { get; set; }

    public void SetLabel(string text) => _labelBlock.Text = text;

    public void SetChecked(bool value)
    {
        if (IsChecked == value)
        {
            return;
        }

        IsChecked = value;
        if (_currentTheme is not null)
        {
            ApplyTheme(_currentTheme);
        }
    }

    public void ApplyTheme(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        _currentTheme = theme;
        Background = ThemeBrushMap.Resolve(
            theme,
            _isHovered ? ThemeToken.PrimarySubtle : ThemeToken.SurfaceElevated);
        BorderBrush = ThemeBrushMap.Resolve(
            theme,
            IsChecked || _isHovered ? ThemeToken.Primary : ThemeToken.Border);
        _labelBlock.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _boxBorder.Background = ThemeBrushMap.Resolve(theme, IsChecked ? ThemeToken.Primary : ThemeToken.Surface);
        _boxBorder.BorderBrush = ThemeBrushMap.Resolve(theme, IsChecked ? ThemeToken.Primary : ThemeToken.Border);
        _checkIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
        _checkIcon.IsVisible = IsChecked;
    }

    private Grid BuildRow()
    {
        var row = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*"),
            ColumnSpacing = 12,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(_boxBorder, 0);
        Grid.SetColumn(_labelBlock, 1);
        row.Children.Add(_boxBorder);
        row.Children.Add(_labelBlock);
        return row;
    }

    private void OnCardPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        IsChecked = !IsChecked;
        if (_currentTheme is not null)
        {
            ApplyTheme(_currentTheme);
        }

        Changed?.Invoke(IsChecked);
    }

    private void OnPointerEntered(object? sender, PointerEventArgs e)
    {
        _isHovered = true;
        if (_currentTheme is not null)
        {
            ApplyTheme(_currentTheme);
        }
    }

    private void OnPointerExited(object? sender, PointerEventArgs e)
    {
        _isHovered = false;
        if (_currentTheme is not null)
        {
            ApplyTheme(_currentTheme);
        }
    }
}

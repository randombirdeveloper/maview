using Avalonia;
using Avalonia.Automation;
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
        FontWeight = FontWeight.SemiBold,
        VerticalAlignment = VerticalAlignment.Center
    };

    private readonly StackPanel _row = new()
    {
        Orientation = Orientation.Horizontal,
        Spacing = 12,
        VerticalAlignment = VerticalAlignment.Center
    };

    private ThemeDefinition? _currentTheme;
    private bool _isHovered;

    public SidebarItemButton(LucideIconKind iconKind, Action onSelected)
    {
        ArgumentNullException.ThrowIfNull(onSelected);
        _icon = VectorIconFactory.Create(iconKind, 18, Brushes.White);
        CornerRadius = new CornerRadius(10);
        Padding = new Thickness(12, 11);
        Cursor = new Cursor(StandardCursorType.Hand);
        Child = BuildRow();
        PointerPressed += (_, _) => onSelected();
        PointerEntered += OnPointerEntered;
        PointerExited += OnPointerExited;
    }

    public bool IsActive { get; set; }

    public void SetTitle(string text)
    {
        _title.Text = text;
        ToolTip.SetTip(this, text);
        AutomationProperties.SetName(this, text);
    }

    public void SetCompactMode(bool isCompact)
    {
        _title.IsVisible = !isCompact;
        _activeBar.IsVisible = !isCompact;
        _row.HorizontalAlignment = isCompact ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        Padding = isCompact ? new Thickness(10, 11) : new Thickness(12, 11);
    }

    public void ApplyTheme(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        _currentTheme = theme;
        Background = ResolveBackground(theme);
        _activeBar.Background = IsActive
            ? ThemeBrushMap.Resolve(theme, ThemeToken.Primary)
            : Brushes.Transparent;
        var fgToken = IsActive ? ThemeToken.Primary : (_isHovered ? ThemeToken.TextPrimary : ThemeToken.TextSecondary);
        _icon.Foreground = ThemeBrushMap.Resolve(theme, fgToken);
        _title.Foreground = ThemeBrushMap.Resolve(
            theme,
            IsActive || _isHovered ? ThemeToken.TextPrimary : ThemeToken.TextSecondary);
    }

    private IBrush ResolveBackground(ThemeDefinition theme)
    {
        if (IsActive)
        {
            return ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle);
        }

        return _isHovered
            ? ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated)
            : Brushes.Transparent;
    }

    private StackPanel BuildRow()
    {
        _row.Children.Add(_activeBar);
        _row.Children.Add(_icon);
        _row.Children.Add(_title);
        return _row;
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

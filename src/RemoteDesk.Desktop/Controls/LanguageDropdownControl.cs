using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Controls;

internal sealed class LanguageDropdownControl : StackPanel
{
    private readonly ILocalizationService _localization;
    private readonly IThemeService _themeService;
    private readonly Action _onChanged;
    private readonly Border _triggerBorder = new()
    {
        CornerRadius = new CornerRadius(10),
        Padding = new Thickness(14, 9),
        BorderThickness = new Thickness(1),
        MinWidth = 215,
        Cursor = new Cursor(StandardCursorType.Hand)
    };

    private readonly Border _menuCard = new()
    {
        CornerRadius = new CornerRadius(10),
        Padding = new Thickness(6),
        BorderThickness = new Thickness(1),
        Margin = new Thickness(0, 6, 0, 0),
        IsVisible = false
    };

    private readonly Border _selectedFlagHost = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _selectedNameText = new() { FontSize = 13.5, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _selectedCodeText = new() { FontSize = 11, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center };
    private readonly Border _selectedCodeBadge = new() { CornerRadius = new CornerRadius(5), Padding = new Thickness(6, 2), VerticalAlignment = VerticalAlignment.Center };
    private readonly PathIcon _chevronIcon;
    private readonly StackPanel _optionsStack = new() { Spacing = 4 };
    private ThemeDefinition? _currentTheme;

    public LanguageDropdownControl(
        ILocalizationService localization,
        IThemeService themeService,
        Action onChanged)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(themeService);
        ArgumentNullException.ThrowIfNull(onChanged);
        _localization = localization;
        _themeService = themeService;
        _onChanged = onChanged;
        _chevronIcon = VectorIconFactory.Create(LucideIconKind.ChevronDown, 14, Brushes.White);
        _selectedCodeBadge.Child = _selectedCodeText;
        _triggerBorder.Child = BuildTriggerGrid();
        _triggerBorder.PointerPressed += OnTriggerPressed;
        _menuCard.Child = _optionsStack;
        Children.Add(_triggerBorder);
        Children.Add(_menuCard);
    }

    public void RefreshState(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        _currentTheme = theme;
        UpdateTriggerContent(theme);
        RebuildOptionItems(theme);
    }

    private Grid BuildTriggerGrid()
    {
        var leftRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center };
        leftRow.Children.Add(_selectedFlagHost);
        leftRow.Children.Add(_selectedNameText);
        leftRow.Children.Add(_selectedCodeBadge);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 10 };
        Grid.SetColumn(leftRow, 0);
        Grid.SetColumn(_chevronIcon, 1);
        grid.Children.Add(leftRow);
        grid.Children.Add(_chevronIcon);
        return grid;
    }

    private void UpdateTriggerContent(ThemeDefinition theme)
    {
        var activeMeta = ResolveActiveMetadata();
        _selectedFlagHost.Child = FlagIconFactory.Create(activeMeta.Code, _themeService);
        _selectedNameText.Text = activeMeta.NativeName;
        _selectedNameText.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _selectedCodeText.Text = activeMeta.Code.ToUpperInvariant();
        _selectedCodeText.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _selectedCodeBadge.Background = ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle);
        _chevronIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        _triggerBorder.Background = ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated);
        _triggerBorder.BorderBrush = ThemeBrushMap.Resolve(theme, _menuCard.IsVisible ? ThemeToken.Primary : ThemeToken.Border);
        _menuCard.Background = ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated);
        _menuCard.BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
    }

    private void RebuildOptionItems(ThemeDefinition theme)
    {
        _optionsStack.Children.Clear();
        foreach (var meta in _localization.AvailableLanguages)
        {
            _optionsStack.Children.Add(BuildOptionRow(meta, theme));
        }
    }

    private Border BuildOptionRow(LocaleMetadata meta, ThemeDefinition theme)
    {
        var isSelected = string.Equals(meta.Code, _localization.CurrentLanguage, StringComparison.OrdinalIgnoreCase);
        var rowGrid = BuildOptionGrid(meta, theme, isSelected);
        var rowBorder = new Border
        {
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10, 8),
            BorderThickness = new Thickness(1),
            Background = ThemeBrushMap.Resolve(theme, isSelected ? ThemeToken.PrimarySubtle : ThemeToken.Surface),
            BorderBrush = ThemeBrushMap.Resolve(theme, isSelected ? ThemeToken.Primary : ThemeToken.Border),
            Cursor = new Cursor(StandardCursorType.Hand),
            Child = rowGrid
        };
        var targetCode = meta.Code;
        rowBorder.PointerPressed += (_, _) => SelectOption(targetCode);
        return rowBorder;
    }

    private Grid BuildOptionGrid(LocaleMetadata meta, ThemeDefinition theme, bool isSelected)
    {
        var left = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center };
        left.Children.Add(FlagIconFactory.Create(meta.Code, _themeService));
        left.Children.Add(new TextBlock
        {
            Text = meta.NativeName,
            FontSize = 13.5,
            FontWeight = isSelected ? FontWeight.Bold : FontWeight.Medium,
            Foreground = ThemeBrushMap.Resolve(theme, isSelected ? ThemeToken.Primary : ThemeToken.TextPrimary),
            VerticalAlignment = VerticalAlignment.Center
        });
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        Grid.SetColumn(left, 0);
        grid.Children.Add(left);
        if (isSelected)
        {
            var check = VectorIconFactory.Create(LucideIconKind.Check, 15, ThemeBrushMap.Resolve(theme, ThemeToken.Primary));
            Grid.SetColumn(check, 1);
            grid.Children.Add(check);
        }

        return grid;
    }

    private LocaleMetadata ResolveActiveMetadata()
    {
        foreach (var meta in _localization.AvailableLanguages)
        {
            if (string.Equals(meta.Code, _localization.CurrentLanguage, StringComparison.OrdinalIgnoreCase))
            {
                return meta;
            }
        }

        return _localization.AvailableLanguages.Count > 0
            ? _localization.AvailableLanguages[0]
            : new LocaleMetadata("en", "English", TextDirection.LeftToRight);
    }

    private void OnTriggerPressed(object? sender, PointerPressedEventArgs e)
    {
        _menuCard.IsVisible = !_menuCard.IsVisible;
        if (_currentTheme is not null)
        {
            UpdateTriggerContent(_currentTheme);
        }
    }

    private void SelectOption(string selectedCode)
    {
        _menuCard.IsVisible = false;
        _localization.SwitchLanguage(selectedCode);
        _onChanged();
    }
}

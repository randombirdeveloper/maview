using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Domain;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Controls;

internal sealed class ThemeStudioModal : Border
{
    private static readonly Dictionary<SchemeId, LocaleKey> SchemeLocaleKeys = new()
    {
        [SchemeId.Light] = ThemingKeys.SchemeLight,
        [SchemeId.Dark] = ThemingKeys.SchemeDark,
        [SchemeId.Gray] = ThemingKeys.SchemeGray,
        [SchemeId.DarkGray] = ThemingKeys.SchemeDarkGray
    };

    private static readonly Dictionary<PaletteId, LocaleKey> PaletteLocaleKeys = new()
    {
        [PaletteId.Red] = ThemingKeys.PaletteRed,
        [PaletteId.Green] = ThemingKeys.PaletteGreen,
        [PaletteId.Blue] = ThemingKeys.PaletteBlue,
        [PaletteId.Yellow] = ThemingKeys.PaletteYellow,
        [PaletteId.Orange] = ThemingKeys.PaletteOrange
    };
    private readonly ILocalizationService _localization;
    private readonly IThemeService _themeService;
    private readonly Action _onChanged;
    private readonly Border _dialogCard = new()
    {
        Width = 660,
        CornerRadius = new CornerRadius(16),
        BorderThickness = new Thickness(1.5),
        Padding = new Thickness(26),
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center
    };

    private readonly PathIcon _studioIcon;
    private readonly PathIcon _closeIcon;
    private readonly TextBlock _titleBlock = new() { FontSize = 20, FontWeight = FontWeight.Bold };
    private readonly TextBlock _subtitleBlock = new() { FontSize = 13, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _schemeHeader = new() { FontSize = 14, FontWeight = FontWeight.SemiBold };
    private readonly TextBlock _paletteHeader = new() { FontSize = 14, FontWeight = FontWeight.SemiBold };
    private readonly Grid _schemesGrid = new() { ColumnDefinitions = new ColumnDefinitions("*,*,*,*"), ColumnSpacing = 12 };
    private readonly Grid _palettesGrid = new() { ColumnDefinitions = new ColumnDefinitions("*,*,*,*,*"), ColumnSpacing = 10 };
    private readonly Button _closeBtn = new() { Padding = new Thickness(8), CornerRadius = new CornerRadius(8) };
    private readonly Button _doneBtn = new() { Padding = new Thickness(22, 10), CornerRadius = new CornerRadius(8), HorizontalAlignment = HorizontalAlignment.Right };

    public ThemeStudioModal(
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
        IsVisible = false;
        _studioIcon = VectorIconFactory.Create(LucideIconKind.Palette, 24, Brushes.White);
        _closeIcon = VectorIconFactory.Create(LucideIconKind.Close, 16, Brushes.White);
        _closeBtn.Content = _closeIcon;
        _closeBtn.Click += (_, _) => Hide();
        _doneBtn.Click += (_, _) => Hide();
        _dialogCard.Child = BuildMainStack();
        Child = _dialogCard;
    }

    public void ShowStudio() => IsVisible = true;

    public void Hide() => IsVisible = false;

    public void RefreshStudio(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UpdateTextLabels();
        ApplyChromeTheme(theme);
        RebuildSchemeCards(theme);
        RebuildPaletteCards(theme);
    }

    private StackPanel BuildMainStack()
    {
        var stack = new StackPanel { Spacing = 18 };
        stack.Children.Add(BuildHeaderGrid());
        stack.Children.Add(_schemeHeader);
        stack.Children.Add(_schemesGrid);
        stack.Children.Add(_paletteHeader);
        stack.Children.Add(_palettesGrid);
        stack.Children.Add(_doneBtn);
        return stack;
    }

    private Grid BuildHeaderGrid()
    {
        var titles = new StackPanel { Spacing = 4 };
        titles.Children.Add(_titleBlock);
        titles.Children.Add(_subtitleBlock);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 14 };
        Grid.SetColumn(_studioIcon, 0);
        Grid.SetColumn(titles, 1);
        Grid.SetColumn(_closeBtn, 2);
        grid.Children.Add(_studioIcon);
        grid.Children.Add(titles);
        grid.Children.Add(_closeBtn);
        return grid;
    }

    private void UpdateTextLabels()
    {
        _titleBlock.Text = _localization[SettingsKeys.ThemeStudioTitle];
        _subtitleBlock.Text = _localization[SettingsKeys.ThemeStudioSubtitle];
        _schemeHeader.Text = _localization[SettingsKeys.ThemeSchemeLabel];
        _paletteHeader.Text = _localization[SettingsKeys.ThemePaletteLabel];
        _doneBtn.Content = _localization[CommonKeys.ActionAccept];
    }

    private void ApplyChromeTheme(ThemeDefinition theme)
    {
        var bg = theme.GetColor(ThemeToken.Background);
        Background = new SolidColorBrush(new Color(220, bg.Red, bg.Green, bg.Blue));
        _dialogCard.Background = ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated);
        _dialogCard.BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _studioIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _closeIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        _closeBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        _titleBlock.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _subtitleBlock.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        _schemeHeader.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _paletteHeader.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _doneBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _doneBtn.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
    }

    private void RebuildSchemeCards(ThemeDefinition activeTheme)
    {
        _schemesGrid.Children.Clear();
        for (var i = 0; i < _themeService.AvailableSchemes.Count; i++)
        {
            var scheme = _themeService.AvailableSchemes[i];
            var card = BuildSchemeCard(scheme, activeTheme);
            Grid.SetColumn(card, i);
            _schemesGrid.Children.Add(card);
        }
    }

    private Border BuildSchemeCard(SchemeId scheme, ThemeDefinition activeTheme)
    {
        var preview = _themeService.Preview(scheme, activeTheme.Palette);
        var isSelected = scheme == activeTheme.Scheme;
        var stack = new StackPanel { Spacing = 10 };
        stack.Children.Add(BuildMiniSchemePreview(preview));
        stack.Children.Add(BuildCardFooter(ResolveSchemeTitle(scheme), activeTheme, isSelected));
        var card = new Border
        {
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12),
            BorderThickness = new Thickness(isSelected ? 2 : 1),
            Background = ThemeBrushMap.Resolve(activeTheme, isSelected ? ThemeToken.PrimarySubtle : ThemeToken.Surface),
            BorderBrush = ThemeBrushMap.Resolve(activeTheme, isSelected ? ThemeToken.Primary : ThemeToken.Border),
            Cursor = new Cursor(StandardCursorType.Hand),
            Child = stack
        };
        card.PointerPressed += (_, _) => SelectScheme(scheme);
        return card;
    }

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
        return new Border
        {
            Height = 52,
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8),
            BorderThickness = new Thickness(1),
            Background = ThemeBrushMap.Resolve(preview, ThemeToken.Background),
            BorderBrush = ThemeBrushMap.Resolve(preview, ThemeToken.Border),
            Child = innerCard
        };
    }

    private void RebuildPaletteCards(ThemeDefinition activeTheme)
    {
        _palettesGrid.Children.Clear();
        for (var i = 0; i < _themeService.AvailablePalettes.Count; i++)
        {
            var palette = _themeService.AvailablePalettes[i];
            var card = BuildPaletteCard(palette, activeTheme);
            Grid.SetColumn(card, i);
            _palettesGrid.Children.Add(card);
        }
    }

    private Border BuildPaletteCard(PaletteId palette, ThemeDefinition activeTheme)
    {
        var preview = _themeService.Preview(activeTheme.Scheme, palette);
        var isSelected = palette == activeTheme.Palette;
        var stack = new StackPanel { Spacing = 10 };
        stack.Children.Add(BuildPaletteSwatches(preview, isSelected));
        stack.Children.Add(new Border { Height = 6, CornerRadius = new CornerRadius(3), Background = ThemeBrushMap.Resolve(preview, ThemeToken.Primary) });
        stack.Children.Add(BuildCardFooter(ResolvePaletteTitle(palette), activeTheme, isSelected));
        var card = new Border
        {
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12),
            BorderThickness = new Thickness(isSelected ? 2 : 1),
            Background = ThemeBrushMap.Resolve(activeTheme, isSelected ? ThemeToken.PrimarySubtle : ThemeToken.Surface),
            BorderBrush = ThemeBrushMap.Resolve(activeTheme, isSelected ? ThemeToken.Primary : ThemeToken.Border),
            Cursor = new Cursor(StandardCursorType.Hand),
            Child = stack
        };
        card.PointerPressed += (_, _) => SelectPalette(palette);
        return card;
    }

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
        row.Children.Add(new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(9), Background = ThemeBrushMap.Resolve(preview, ThemeToken.PrimaryHover) });
        row.Children.Add(new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(9), Background = ThemeBrushMap.Resolve(preview, ThemeToken.PrimaryPressed) });
        return row;
    }

    private static Grid BuildCardFooter(string label, ThemeDefinition activeTheme, bool isSelected)
    {
        var text = new TextBlock
        {
            Text = label,
            FontSize = 12.5,
            FontWeight = isSelected ? FontWeight.Bold : FontWeight.SemiBold,
            Foreground = ThemeBrushMap.Resolve(activeTheme, isSelected ? ThemeToken.Primary : ThemeToken.TextPrimary),
            VerticalAlignment = VerticalAlignment.Center
        };
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        Grid.SetColumn(text, 0);
        grid.Children.Add(text);
        return grid;
    }

    private string ResolveSchemeTitle(SchemeId scheme) =>
        _localization[SchemeLocaleKeys[scheme]];

    private string ResolvePaletteTitle(PaletteId palette) =>
        _localization[PaletteLocaleKeys[palette]];

    private void SelectScheme(SchemeId scheme)
    {
        _themeService.Apply(scheme, _themeService.CurrentTheme.Palette);
        _onChanged();
    }

    private void SelectPalette(PaletteId palette)
    {
        _themeService.Apply(_themeService.CurrentTheme.Scheme, palette);
        _onChanged();
    }
}

using Avalonia;
using Avalonia.Controls;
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
        MaxWidth = 660,
        Margin = new Thickness(24),
        CornerRadius = new CornerRadius(16),
        BorderThickness = new Thickness(1.5),
        Padding = new Thickness(26),
        HorizontalAlignment = HorizontalAlignment.Stretch,
        VerticalAlignment = VerticalAlignment.Center
    };

    private readonly PathIcon _studioIcon;
    private readonly PathIcon _closeIcon;
    private readonly TextBlock _titleBlock = new() { FontSize = 20, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _subtitleBlock = new() { FontSize = 13, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _schemeHeader = new() { FontSize = 14, FontWeight = FontWeight.SemiBold };
    private readonly TextBlock _paletteHeader = new() { FontSize = 14, FontWeight = FontWeight.SemiBold };
    private readonly Grid _schemesGrid = new() { ColumnDefinitions = new ColumnDefinitions("*,*,*,*"), ColumnSpacing = 12, RowSpacing = 12 };
    private readonly Grid _palettesGrid = new() { ColumnDefinitions = new ColumnDefinitions("*,*,*,*,*"), ColumnSpacing = 10, RowSpacing = 10 };
    private readonly Button _closeBtn = new() { Padding = new Thickness(8), CornerRadius = new CornerRadius(8) };
    private readonly Button _doneBtn = new() { Padding = new Thickness(22, 10), CornerRadius = new CornerRadius(8), HorizontalAlignment = HorizontalAlignment.Right };
    private bool _isCompact;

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
        Child = new ScrollViewer
        {
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            Content = _dialogCard
        };
    }

    public void ShowStudio() => IsVisible = true;

    public void Hide() => IsVisible = false;

    public void ApplyResponsiveLayout(double windowWidth)
    {
        var compact = windowWidth < 760;
        if (_isCompact == compact)
        {
            return;
        }

        _isCompact = compact;
        ArrangeGridItems(_schemesGrid, compact ? 2 : 4);
        ArrangeGridItems(_palettesGrid, compact ? 3 : 5);
    }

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
        ToolTip.SetTip(_closeBtn, _localization[CommonKeys.ActionCancel]);
    }

    private void ApplyChromeTheme(ThemeDefinition theme)
    {
        Background = ThemeBrushMap.ResolveTranslucent(theme, ThemeToken.Background, 220);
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
            var preview = _themeService.Preview(scheme, activeTheme.Palette);
            var card = ThemeStudioPreviewBuilder.CreateSchemeCard(preview, activeTheme, ResolveSchemeTitle(scheme));
            card.PointerPressed += (_, _) => SelectScheme(scheme);
            _schemesGrid.Children.Add(card);
        }

        ArrangeGridItems(_schemesGrid, _isCompact ? 2 : 4);
    }

    private void RebuildPaletteCards(ThemeDefinition activeTheme)
    {
        _palettesGrid.Children.Clear();
        for (var i = 0; i < _themeService.AvailablePalettes.Count; i++)
        {
            var palette = _themeService.AvailablePalettes[i];
            var preview = _themeService.Preview(activeTheme.Scheme, palette);
            var card = ThemeStudioPreviewBuilder.CreatePaletteCard(preview, activeTheme, ResolvePaletteTitle(palette));
            card.PointerPressed += (_, _) => SelectPalette(palette);
            _palettesGrid.Children.Add(card);
        }

        ArrangeGridItems(_palettesGrid, _isCompact ? 3 : 5);
    }

    private static void ArrangeGridItems(Grid grid, int columns)
    {
        var count = grid.Children.Count;
        var rows = Math.Max(1, (count + columns - 1) / columns);
        grid.ColumnDefinitions = new ColumnDefinitions(string.Join(",", Enumerable.Repeat("*", columns)));
        grid.RowDefinitions = new RowDefinitions(string.Join(",", Enumerable.Repeat("Auto", rows)));
        for (var i = 0; i < count; i++)
        {
            Grid.SetColumn(grid.Children[i], i % columns);
            Grid.SetRow(grid.Children[i], i / columns);
        }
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

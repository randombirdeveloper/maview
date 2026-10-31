using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Domain;
using RemoteDesk.Extensions.Abstractions;
using RemoteDesk.Extensions.Host.Lifecycle;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Controls;

internal sealed class ExtensionHostCard : Border
{
    private readonly ExtensionCatalogBootstrapper _bootstrapper;
    private readonly Action? _onExtensionChanged;
    private readonly TextBlock _titleBlock = new() { FontSize = 17, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _descBlock = new() { FontSize = 12.5, TextWrapping = TextWrapping.Wrap };
    private readonly StackPanel _rowsStack = new() { Spacing = 10 };
    private ILocalizer? _localizer;
    private ThemeDefinition? _theme;

    public ExtensionHostCard(ExtensionCatalogBootstrapper bootstrapper, Action? onExtensionChanged = null)
    {
        ArgumentNullException.ThrowIfNull(bootstrapper);
        _bootstrapper = bootstrapper;
        _onExtensionChanged = onExtensionChanged;
        CornerRadius = new CornerRadius(16);
        Padding = new Thickness(22);
        BorderThickness = new Thickness(1);
        var root = new StackPanel { Spacing = 14 };
        root.Children.Add(_titleBlock);
        root.Children.Add(_descBlock);
        root.Children.Add(_rowsStack);
        Child = root;
    }

    public void RefreshCard(ILocalizer localizer, ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        ArgumentNullException.ThrowIfNull(theme);
        _localizer = localizer;
        _theme = theme;
        _titleBlock.Text = localizer[SecurityKeys.ExtensionsCardTitle];
        _descBlock.Text = localizer[SecurityKeys.ExtensionsCardDesc];
        Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Border);
        _titleBlock.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _descBlock.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        RebuildRows();
    }

    private void RebuildRows()
    {
        if (_localizer is null || _theme is null)
        {
            return;
        }

        _rowsStack.Children.Clear();
        foreach (var item in ExtensionCatalogBootstrapper.Catalog)
        {
            _rowsStack.Children.Add(BuildExtensionRow(item));
        }
    }

    private Border BuildExtensionRow((ExtensionId Id, string Folder, LocaleKey TitleKey) item)
    {
        var isActive = _bootstrapper.GetState(item.Id) == ExtensionState.Active;
        var info = BuildExtensionInfo(item, isActive);
        var toggleBtn = BuildToggleButton(item, isActive);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 12 };
        Grid.SetColumn(info, 0);
        Grid.SetColumn(toggleBtn, 1);
        grid.Children.Add(info);
        grid.Children.Add(toggleBtn);
        return new Border
        {
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(14, 10),
            BorderThickness = new Thickness(1),
            Background = ThemeBrushMap.Resolve(_theme!, ThemeToken.SurfaceElevated),
            BorderBrush = ThemeBrushMap.Resolve(_theme!, isActive ? ThemeToken.Primary : ThemeToken.Border),
            Child = grid
        };
    }

    private StackPanel BuildExtensionInfo(
        (ExtensionId Id, string Folder, LocaleKey TitleKey) item,
        bool isActive)
    {
        var displayName = _localizer![item.TitleKey];
        var stateText = _localizer[isActive ? SecurityKeys.ExtensionStateActive : SecurityKeys.ExtensionStateDisabled];
        var stack = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(new TextBlock
        {
            Text = $"{displayName} ({item.Id.Value})",
            FontSize = 13.5,
            FontWeight = FontWeight.Bold,
            TextWrapping = TextWrapping.Wrap,
            Foreground = ThemeBrushMap.Resolve(_theme!, ThemeToken.TextPrimary)
        });
        stack.Children.Add(new TextBlock
        {
            Text = stateText,
            FontSize = 11.5,
            FontWeight = FontWeight.SemiBold,
            TextWrapping = TextWrapping.Wrap,
            Foreground = ThemeBrushMap.Resolve(_theme!, isActive ? ThemeToken.Success : ThemeToken.TextSecondary)
        });
        return stack;
    }

    private Button BuildToggleButton(
        (ExtensionId Id, string Folder, LocaleKey TitleKey) item,
        bool isActive)
    {
        var btn = new Button
        {
            Content = _localizer![isActive ? SecurityKeys.ExtensionUnloadAction : SecurityKeys.ExtensionLoadAction],
            Padding = new Thickness(12, 7),
            CornerRadius = new CornerRadius(8),
            FontWeight = FontWeight.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
            Background = ThemeBrushMap.Resolve(_theme!, isActive ? ThemeToken.Surface : ThemeToken.Primary),
            Foreground = ThemeBrushMap.Resolve(_theme!, isActive ? ThemeToken.TextPrimary : ThemeToken.OnPrimary)
        };
        var targetId = item.Id;
        var targetFolder = item.Folder;
        btn.Click += async (_, _) =>
        {
            await _bootstrapper.ToggleExtensionAsync(targetId, targetFolder, CancellationToken.None).ConfigureAwait(true);
            RebuildRows();
            _onExtensionChanged?.Invoke();
        };
        return btn;
    }
}

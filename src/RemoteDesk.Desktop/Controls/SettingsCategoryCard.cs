using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Domain;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Controls;

internal sealed class SettingsCategoryCard : Border
{
    private readonly LocaleKey _titleKey;
    private readonly UserPreferencesStore _preferences;
    private readonly IReadOnlyList<(LocaleKey Key, bool Initial, StyledCheckBox Control)> _toggles;
    private readonly Border _iconBadge = new()
    {
        Width = 36,
        Height = 36,
        CornerRadius = new CornerRadius(10),
        VerticalAlignment = VerticalAlignment.Center
    };

    private readonly PathIcon _sectionIcon;
    private readonly TextBlock _titleBlock = new()
    {
        FontSize = 15,
        FontWeight = FontWeight.Bold,
        TextWrapping = TextWrapping.Wrap,
        VerticalAlignment = VerticalAlignment.Center
    };

    public SettingsCategoryCard(
        (LucideIconKind Icon, LocaleKey TitleKey) header,
        IReadOnlyList<(LocaleKey Key, bool InitialChecked)> definitions,
        UserPreferencesStore preferences)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        ArgumentNullException.ThrowIfNull(preferences);
        _titleKey = header.TitleKey;
        _preferences = preferences;
        _sectionIcon = VectorIconFactory.Create(header.Icon, 17, Brushes.White);
        _iconBadge.Child = _sectionIcon;
        _toggles = CreateToggles(definitions, preferences);
        CornerRadius = new CornerRadius(14);
        Padding = new Thickness(20);
        BorderThickness = new Thickness(1);
        Child = BuildCardStack();
    }

    public void SyncPreferences()
    {
        foreach (var (key, initial, toggle) in _toggles)
        {
            toggle.SetChecked(_preferences.GetFlag(key, initial));
        }
    }

    public void ApplyLocalization(ILocalizer localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        _titleBlock.Text = localizer[_titleKey];
        foreach (var (key, _, toggle) in _toggles)
        {
            toggle.SetLabel(localizer[key]);
        }
    }

    public void ApplyTheme(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Border);
        _iconBadge.Background = ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle);
        _sectionIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _titleBlock.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        foreach (var (_, _, toggle) in _toggles)
        {
            toggle.ApplyTheme(theme);
        }
    }

    private static List<(LocaleKey Key, bool Initial, StyledCheckBox Control)> CreateToggles(
        IReadOnlyList<(LocaleKey Key, bool InitialChecked)> definitions,
        UserPreferencesStore preferences)
    {
        var list = new List<(LocaleKey Key, bool Initial, StyledCheckBox Control)>(definitions.Count);
        foreach (var (key, initial) in definitions)
        {
            var current = preferences.GetFlag(key, initial);
            var targetKey = key;
            var box = new StyledCheckBox(current, val => preferences.SetFlag(targetKey, val));
            list.Add((key, initial, box));
        }

        return list;
    }

    private StackPanel BuildCardStack()
    {
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 12 };
        Grid.SetColumn(_iconBadge, 0);
        Grid.SetColumn(_titleBlock, 1);
        header.Children.Add(_iconBadge);
        header.Children.Add(_titleBlock);
        var stack = new StackPanel { Spacing = 12 };
        stack.Children.Add(header);
        foreach (var (_, _, toggle) in _toggles)
        {
            stack.Children.Add(toggle);
        }

        return stack;
    }
}

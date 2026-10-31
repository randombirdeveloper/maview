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
    private readonly IReadOnlyList<(LocaleKey Key, StyledCheckBox Control)> _toggles;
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
        VerticalAlignment = VerticalAlignment.Center
    };

    public SettingsCategoryCard(
        LucideIconKind iconKind,
        LocaleKey titleKey,
        IReadOnlyList<(LocaleKey Key, bool InitialChecked)> definitions,
        UserPreferencesStore preferences)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        ArgumentNullException.ThrowIfNull(preferences);
        _titleKey = titleKey;
        _sectionIcon = VectorIconFactory.Create(iconKind, 17, Brushes.White);
        _iconBadge.Child = _sectionIcon;
        _toggles = CreateToggles(definitions, preferences);
        CornerRadius = new CornerRadius(14);
        Padding = new Thickness(20);
        BorderThickness = new Thickness(1);
        Child = BuildCardStack();
    }

    public void ApplyLocalization(ILocalizer localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        _titleBlock.Text = localizer[_titleKey];
        foreach (var (key, toggle) in _toggles)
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
        foreach (var (_, toggle) in _toggles)
        {
            toggle.ApplyTheme(theme);
        }
    }

    private static List<(LocaleKey Key, StyledCheckBox Control)> CreateToggles(
        IReadOnlyList<(LocaleKey Key, bool InitialChecked)> definitions,
        UserPreferencesStore preferences)
    {
        var list = new List<(LocaleKey Key, StyledCheckBox Control)>(definitions.Count);
        foreach (var (key, initial) in definitions)
        {
            var current = preferences.GetFlag(key, initial);
            var targetKey = key;
            var box = new StyledCheckBox(current, val => preferences.SetFlag(targetKey, val));
            list.Add((key, box));
        }

        return list;
    }

    private StackPanel BuildCardStack()
    {
        var header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        header.Children.Add(_iconBadge);
        header.Children.Add(_titleBlock);
        var stack = new StackPanel { Spacing = 12 };
        stack.Children.Add(header);
        foreach (var (_, toggle) in _toggles)
        {
            stack.Children.Add(toggle);
        }

        return stack;
    }
}

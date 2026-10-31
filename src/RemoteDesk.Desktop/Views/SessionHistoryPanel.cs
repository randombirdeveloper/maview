using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Views;

internal sealed class SessionHistoryPanel : Border
{
    private readonly Action<string> _onReconnect;
    private readonly TextBlock _headerTitle = new() { FontSize = 18, FontWeight = FontWeight.Bold };
    private readonly StackPanel _rowsPanel = new() { Spacing = 10 };
    private readonly List<(string PeerName, string PeerId, string Duration)> _entries =
    [
        ("Workstation-PRO", "739 104 825", "42 min • TLS 1.3"),
        ("Design-Studio-X1", "518 209 441", "18 min • TLS 1.3"),
        ("Production-Node", "309 884 112", "9 min • TLS 1.3")
    ];

    private ILocalizer? _localizer;
    private ThemeDefinition? _theme;

    public SessionHistoryPanel(Action<string> onReconnect)
    {
        ArgumentNullException.ThrowIfNull(onReconnect);
        _onReconnect = onReconnect;
        CornerRadius = new CornerRadius(14);
        Padding = new Thickness(24);
        BorderThickness = new Thickness(1);
        var root = new StackPanel { Spacing = 14 };
        root.Children.Add(_headerTitle);
        root.Children.Add(_rowsPanel);
        Child = root;
    }

    public void AddSession(string peerId)
    {
        var clean = string.IsNullOrWhiteSpace(peerId) ? "739 104 825" : peerId.Trim();
        _entries.Insert(0, ($"Maview-Host ({clean})", clean, "1 min • TLS 1.3"));
        RebuildRows();
    }

    public void ApplyLocalization(ILocalizer localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        _localizer = localizer;
        _headerTitle.Text = localizer[SessionKeys.ListTitle];
        RebuildRows();
    }

    public void ApplyTheme(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        _theme = theme;
        Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Border);
        _headerTitle.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        RebuildRows();
    }

    private void RebuildRows()
    {
        if (_localizer is null || _theme is null)
        {
            return;
        }

        _rowsPanel.Children.Clear();
        if (_entries.Count == 0)
        {
            _rowsPanel.Children.Add(new TextBlock
            {
                Text = _localizer[SessionKeys.ListEmpty],
                Foreground = ThemeBrushMap.Resolve(_theme, ThemeToken.TextSecondary)
            });
            return;
        }

        for (var i = 0; i < _entries.Count; i++)
        {
            _rowsPanel.Children.Add(BuildSessionRow(i, _entries[i]));
        }
    }

    private Border BuildSessionRow(int index, (string PeerName, string PeerId, string Duration) entry)
    {
        var rowCard = new Border
        {
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(14, 10),
            BorderThickness = new Thickness(1),
            Background = ThemeBrushMap.Resolve(_theme!, ThemeToken.SurfaceElevated),
            BorderBrush = ThemeBrushMap.Resolve(_theme!, ThemeToken.Border)
        };
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 14 };
        var icon = VectorIconFactory.Create(LucideIconKind.Monitor, 18, ThemeBrushMap.Resolve(_theme!, ThemeToken.Primary));
        var info = BuildRowText(entry.PeerName, entry.PeerId, entry.Duration);
        var actions = BuildRowActions(index, entry.PeerId);
        Grid.SetColumn(icon, 0);
        Grid.SetColumn(info, 1);
        Grid.SetColumn(actions, 2);
        grid.Children.Add(icon);
        grid.Children.Add(info);
        grid.Children.Add(actions);
        rowCard.Child = grid;
        return rowCard;
    }

    private StackPanel BuildRowText(string peerName, string peerId, string duration)
    {
        var stack = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(new TextBlock
        {
            Text = $"{peerName}  •  {peerId}",
            FontSize = 14,
            FontWeight = FontWeight.SemiBold,
            Foreground = ThemeBrushMap.Resolve(_theme!, ThemeToken.TextPrimary)
        });
        stack.Children.Add(new TextBlock
        {
            Text = duration,
            FontSize = 12,
            Foreground = ThemeBrushMap.Resolve(_theme!, ThemeToken.TextSecondary)
        });
        return stack;
    }

    private StackPanel BuildRowActions(int index, string peerId)
    {
        var reconnectBtn = new Button
        {
            Content = _localizer![CommonKeys.ActionReconnect],
            Padding = new Thickness(12, 6),
            CornerRadius = new CornerRadius(6),
            Background = ThemeBrushMap.Resolve(_theme!, ThemeToken.Primary),
            Foreground = ThemeBrushMap.Resolve(_theme!, ThemeToken.OnPrimary)
        };
        reconnectBtn.Click += (_, _) => _onReconnect(peerId);
        var removeBtn = new Button
        {
            Content = VectorIconFactory.Create(LucideIconKind.Trash, 14, ThemeBrushMap.Resolve(_theme!, ThemeToken.TextSecondary)),
            Padding = new Thickness(8, 6),
            CornerRadius = new CornerRadius(6),
            Background = ThemeBrushMap.Resolve(_theme!, ThemeToken.Surface)
        };
        removeBtn.Click += (_, _) => RemoveAt(index);
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        panel.Children.Add(reconnectBtn);
        panel.Children.Add(removeBtn);
        return panel;
    }

    private void RemoveAt(int index)
    {
        if (index >= 0 && index < _entries.Count)
        {
            _entries.RemoveAt(index);
            RebuildRows();
        }
    }
}

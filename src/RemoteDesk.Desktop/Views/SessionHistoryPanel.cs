using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Controls;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Domain;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Sessions.Retention;
using RemoteDesk.Sessions.Thumbnails;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Views;

internal sealed class SessionHistoryPanel : Border
{
    private readonly DesktopAppServices _services;
    private readonly ActiveSessionController _controller;
    private readonly Action<SessionRecord> _onReconnect;
    private readonly TextBlock _headerTitle = new() { FontSize = 19, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 12, 4) };
    private readonly TextBlock _countText = new() { FontSize = 12, FontWeight = FontWeight.Bold };
    private readonly Border _countBadge = new() { CornerRadius = new CornerRadius(6), Padding = new Thickness(9, 4), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 4) };
    private readonly Button _sweepBtn = new() { Padding = new Thickness(12, 7), CornerRadius = new CornerRadius(8) };
    private readonly Button _refreshBtn = new() { Padding = new Thickness(10, 7), CornerRadius = new CornerRadius(8) };
    private readonly PathIcon _refreshIcon;
    private readonly StyledTextInput _searchInput = new(LucideIconKind.Monitor, string.Empty);
    private readonly StackPanel _rowsPanel = new() { Spacing = 10 };
    private readonly Dictionary<SessionId, (SessionRecord Record, ThumbnailReadResult Thumbnail)> _recordsById = [];
    private List<SessionId> _orderedIds = [];
    private ILocalizer? _localizer;
    private ThemeDefinition? _theme;
    private bool _isCompact;

    public SessionHistoryPanel(
        DesktopAppServices services,
        ActiveSessionController controller,
        Action<SessionRecord> onReconnect)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(onReconnect);
        _services = services;
        _controller = controller;
        _onReconnect = onReconnect;
        _refreshIcon = VectorIconFactory.Create(LucideIconKind.Refresh, 15, Brushes.White);
        _countBadge.Child = _countText;
        _refreshBtn.Content = _refreshIcon;
        CornerRadius = new CornerRadius(16);
        Padding = new Thickness(24);
        BorderThickness = new Thickness(1);
        _searchInput.TextChanged = _ => RebuildRows();
        _sweepBtn.Click += async (_, _) => await SweepExpiredSessionsAsync().ConfigureAwait(true);
        _refreshBtn.Click += async (_, _) => await ReloadFromDatabaseAsync().ConfigureAwait(true);
        var root = new StackPanel { Spacing = 16 };
        root.Children.Add(BuildHeaderGrid());
        root.Children.Add(_searchInput);
        root.Children.Add(_rowsPanel);
        Child = root;
    }

    public void ApplyResponsiveLayout(double availableWidth)
    {
        _isCompact = availableWidth < 680;
        foreach (var child in _rowsPanel.Children.OfType<SessionHistoryRowCard>())
        {
            child.SetCompactMode(_isCompact);
        }
    }

    public async Task ReloadFromDatabaseAsync()
    {
        var list = await _services.SessionCatalog.ListAsync(CancellationToken.None).ConfigureAwait(true);
        _recordsById.Clear();
        _orderedIds = list.Select(s => s.Id).ToList();
        foreach (var session in list)
        {
            var thumb = await _services.ThumbnailStore.ReadVerifiedAsync(session.Id, CancellationToken.None).ConfigureAwait(true);
            _services.ThumbnailCache.TryTouch(session.Id);
            _recordsById[session.Id] = (session, thumb);
        }

        RebuildRows();
    }

    public void ApplyLocalization(ILocalizer localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        _localizer = localizer;
        _headerTitle.Text = localizer[SessionKeys.ListTitle];
        _sweepBtn.Content = localizer[SessionKeys.SweepExpiredAction];
        _searchInput.ConfigureText(string.Empty, localizer[SessionKeys.SearchPlaceholder]);
        ToolTip.SetTip(_refreshBtn, localizer[SecurityKeys.AuditRefreshAction]);
        RebuildRows();
    }

    public void ApplyTheme(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        _theme = theme;
        Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Border);
        _headerTitle.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _countBadge.Background = ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle);
        _countText.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _sweepBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated);
        _sweepBtn.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _refreshBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle);
        _refreshIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _searchInput.ApplyTheme(theme);
        RebuildRows();
    }

    private Grid BuildHeaderGrid()
    {
        var left = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        left.Children.Add(_headerTitle);
        left.Children.Add(_countBadge);
        var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(_sweepBtn);
        right.Children.Add(_refreshBtn);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 12 };
        Grid.SetColumn(left, 0);
        Grid.SetColumn(right, 1);
        grid.Children.Add(left);
        grid.Children.Add(right);
        return grid;
    }

    private void UpdateCountBadge(ILocalizer localizer, int count)
    {
        var args = new Dictionary<string, object?>(StringComparer.Ordinal) { ["count"] = count };
        _countText.Text = localizer.Format(SessionKeys.Count, args);
    }

    private List<SessionId> GetFilteredIds()
    {
        var query = _searchInput.Text.Trim();
        if (string.IsNullOrEmpty(query))
        {
            return _orderedIds;
        }

        return _orderedIds.Where(id => MatchesFilter(id, query)).ToList();
    }

    private bool MatchesFilter(SessionId id, string query) =>
        _recordsById.TryGetValue(id, out var entry) &&
        (entry.Record.Peer.Name.Value.Contains(query, StringComparison.OrdinalIgnoreCase) ||
         entry.Record.Peer.Id.Value.Contains(query, StringComparison.OrdinalIgnoreCase));

    private void RebuildRows()
    {
        if (_localizer is null || _theme is null)
        {
            return;
        }

        var visibleIds = GetFilteredIds();
        UpdateCountBadge(_localizer, visibleIds.Count);
        _rowsPanel.Children.Clear();
        if (visibleIds.Count == 0)
        {
            _rowsPanel.Children.Add(new TextBlock
            {
                Text = _localizer[SessionKeys.ListEmpty],
                Foreground = ThemeBrushMap.Resolve(_theme, ThemeToken.TextSecondary)
            });
            return;
        }

        foreach (var id in visibleIds)
        {
            if (_recordsById.TryGetValue(id, out var entry))
            {
                var row = new SessionHistoryRowCard(entry.Record, entry.Thumbnail, (_services, _theme, _onReconnect, DeleteBySessionId));
                row.SetCompactMode(_isCompact);
                _rowsPanel.Children.Add(row);
            }
        }
    }

    private async Task SweepExpiredSessionsAsync()
    {
        await _services.RetentionSweeper.SweepExpiredAsync(RetentionPolicy.Default, CancellationToken.None).ConfigureAwait(true);
        await ReloadFromDatabaseAsync().ConfigureAwait(true);
    }

    private async void DeleteBySessionId(SessionId sessionId)
    {
        if (_controller.ActiveSession?.Id == sessionId)
        {
            await _controller.DisconnectActiveAsync(CancellationToken.None).ConfigureAwait(true);
        }

        await _services.SessionCatalog.DeleteAsync(sessionId, CancellationToken.None).ConfigureAwait(true);
        await ReloadFromDatabaseAsync().ConfigureAwait(true);
    }
}

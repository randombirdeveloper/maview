using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Domain;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Sessions.Thumbnails;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Controls;

internal sealed class SessionHistoryRowCard : Border
{
    private readonly DesktopAppServices _services;
    private readonly ThemeDefinition _theme;
    private readonly Grid _rowGrid = new() { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 16, RowSpacing = 10 };
    private readonly StackPanel _actionsPanel;

    public SessionHistoryRowCard(
        SessionRecord session,
        ThumbnailReadResult thumbnail,
        (DesktopAppServices Services, ThemeDefinition Theme, Action<SessionRecord> OnReconnect, Action<SessionId> OnDelete) context)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(thumbnail);
        _services = context.Services;
        _theme = context.Theme;
        _actionsPanel = BuildActions(session, context.OnReconnect, context.OnDelete);
        CornerRadius = new CornerRadius(12);
        Padding = new Thickness(14, 12);
        BorderThickness = new Thickness(1);
        Background = ThemeBrushMap.Resolve(_theme, ThemeToken.SurfaceElevated);
        BorderBrush = ThemeBrushMap.Resolve(
            _theme,
            session.IsActive ? ThemeToken.SessionActiveIndicator : ThemeToken.Border);
        Child = BuildGrid(session, thumbnail);
    }

    public void SetCompactMode(bool isCompact)
    {
        if (isCompact)
        {
            _rowGrid.ColumnDefinitions = new ColumnDefinitions("Auto,*");
            _rowGrid.RowDefinitions = new RowDefinitions("Auto,Auto");
            Grid.SetColumn(_actionsPanel, 1);
            Grid.SetRow(_actionsPanel, 1);
            return;
        }

        _rowGrid.ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto");
        _rowGrid.RowDefinitions = new RowDefinitions("Auto");
        Grid.SetColumn(_actionsPanel, 2);
        Grid.SetRow(_actionsPanel, 0);
    }

    private Grid BuildGrid(SessionRecord session, ThumbnailReadResult thumbnail)
    {
        var thumbFrame = BuildThumbnailPreview(thumbnail);
        var infoStack = BuildInfoColumn(session, thumbnail);
        Grid.SetColumn(thumbFrame, 0);
        Grid.SetColumn(infoStack, 1);
        Grid.SetColumn(_actionsPanel, 2);
        _rowGrid.Children.Add(thumbFrame);
        _rowGrid.Children.Add(infoStack);
        _rowGrid.Children.Add(_actionsPanel);
        return _rowGrid;
    }

    private Border BuildThumbnailPreview(ThumbnailReadResult thumbnail)
    {
        var bmp = FrameBitmapRenderer.CreateFromThumbnail(thumbnail);
        var img = new Image { Source = bmp, Stretch = Stretch.UniformToFill };
        return new Border
        {
            Width = 104,
            Height = 58,
            CornerRadius = new CornerRadius(8),
            ClipToBounds = true,
            BorderThickness = new Thickness(1),
            BorderBrush = ThemeBrushMap.Resolve(_theme, ThemeToken.Primary),
            Child = img
        };
    }

    private StackPanel BuildInfoColumn(SessionRecord session, ThumbnailReadResult thumbnail)
    {
        var titleRow = BuildTitleWithBadge(session, thumbnail);
        var duration = (session.EndedAt ?? _services.TimeProvider.GetUtcNow()) - session.StartedAt;
        var metaText = $"{session.Peer.Id.Value}  •  {_services.CultureFormatter.FormatDate(session.StartedAt)}  •  {_services.CultureFormatter.FormatDuration(duration)}";
        var stack = new StackPanel { Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(titleRow);
        stack.Children.Add(new TextBlock
        {
            Text = metaText,
            FontSize = 12.5,
            TextWrapping = TextWrapping.Wrap,
            Foreground = ThemeBrushMap.Resolve(_theme, ThemeToken.TextSecondary)
        });
        return stack;
    }

    private WrapPanel BuildTitleWithBadge(SessionRecord session, ThumbnailReadResult thumbnail)
    {
        var badge = CreateStatusBadge(session, thumbnail);
        var row = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(new TextBlock
        {
            Text = _services.TitleFormatter.Format(session),
            FontSize = 14.5,
            FontWeight = FontWeight.Bold,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 10, 2),
            Foreground = ThemeBrushMap.Resolve(_theme, ThemeToken.TextPrimary)
        });
        row.Children.Add(badge);
        return row;
    }

    private Border CreateStatusBadge(SessionRecord session, ThumbnailReadResult thumbnail)
    {
        var badgeText = session.IsActive
            ? _services.Localization[SessionKeys.BadgeActive]
            : _services.Localization[SessionKeys.BadgeVerified];
        var badgeToken = session.IsActive
            ? ThemeToken.SessionActiveIndicator
            : (thumbnail.IsPlaceholder ? ThemeToken.Warning : ThemeToken.Success);
        return new Border
        {
            CornerRadius = new CornerRadius(5),
            Padding = new Thickness(7, 2),
            Margin = new Thickness(0, 0, 0, 2),
            Background = ThemeBrushMap.Resolve(_theme, ThemeToken.PrimarySubtle),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = badgeText,
                FontSize = 10.5,
                FontWeight = FontWeight.Bold,
                Foreground = ThemeBrushMap.Resolve(_theme, badgeToken)
            }
        };
    }

    private StackPanel BuildActions(
        SessionRecord session,
        Action<SessionRecord> onReconnect,
        Action<SessionId> onDelete)
    {
        var reconnectBtn = CreateReconnectButton(session, onReconnect);
        var removeBtn = CreateDeleteButton(session.Id, onDelete);
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        panel.Children.Add(reconnectBtn);
        panel.Children.Add(removeBtn);
        return panel;
    }

    private Button CreateReconnectButton(SessionRecord session, Action<SessionRecord> onReconnect)
    {
        var btn = new Button
        {
            Content = _services.Localization[CommonKeys.ActionReconnect],
            Padding = new Thickness(14, 7),
            CornerRadius = new CornerRadius(8),
            FontWeight = FontWeight.SemiBold,
            Background = ThemeBrushMap.Resolve(_theme, ThemeToken.Primary),
            Foreground = ThemeBrushMap.Resolve(_theme, ThemeToken.OnPrimary)
        };
        btn.Click += (_, _) => onReconnect(session);
        return btn;
    }

    private Button CreateDeleteButton(SessionId targetId, Action<SessionId> onDelete)
    {
        var btn = new Button
        {
            Content = VectorIconFactory.Create(LucideIconKind.Trash, 15, ThemeBrushMap.Resolve(_theme, ThemeToken.TextSecondary)),
            Padding = new Thickness(9, 7),
            CornerRadius = new CornerRadius(8),
            Background = ThemeBrushMap.Resolve(_theme, ThemeToken.Surface)
        };
        ToolTip.SetTip(btn, _services.Localization[CommonKeys.ActionDelete]);
        btn.Click += (_, _) => onDelete(targetId);
        return btn;
    }
}

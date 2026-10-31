using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Domain;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Sessions.Thumbnails;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Controls;

internal sealed class SessionHistoryRowCard : Border
{
    public SessionHistoryRowCard(
        SessionRecord session,
        ThumbnailReadResult thumbnail,
        (DesktopAppServices Services, ThemeDefinition Theme, Action<SessionRecord> OnReconnect, Action<SessionId> OnDelete) context)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(thumbnail);
        CornerRadius = new CornerRadius(12);
        Padding = new Thickness(14, 12);
        BorderThickness = new Thickness(1);
        Background = ThemeBrushMap.Resolve(context.Theme, ThemeToken.SurfaceElevated);
        BorderBrush = ThemeBrushMap.Resolve(
            context.Theme,
            session.IsActive ? ThemeToken.SessionActiveIndicator : ThemeToken.Border);
        Child = BuildGrid(session, thumbnail, context);
    }

    private static Grid BuildGrid(
        SessionRecord session,
        ThumbnailReadResult thumbnail,
        (DesktopAppServices Services, ThemeDefinition Theme, Action<SessionRecord> OnReconnect, Action<SessionId> OnDelete) ctx)
    {
        var thumbFrame = BuildThumbnailPreview(thumbnail, ctx.Theme);
        var infoStack = BuildInfoColumn(session, thumbnail, ctx.Services, ctx.Theme);
        var actions = BuildActions(session, ctx);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 16 };
        Grid.SetColumn(thumbFrame, 0);
        Grid.SetColumn(infoStack, 1);
        Grid.SetColumn(actions, 2);
        grid.Children.Add(thumbFrame);
        grid.Children.Add(infoStack);
        grid.Children.Add(actions);
        return grid;
    }

    private static Border BuildThumbnailPreview(ThumbnailReadResult thumbnail, ThemeDefinition theme)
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
            BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Primary),
            Child = img
        };
    }

    private static StackPanel BuildInfoColumn(
        SessionRecord session,
        ThumbnailReadResult thumbnail,
        DesktopAppServices services,
        ThemeDefinition theme)
    {
        var titleRow = BuildTitleWithBadge(session, thumbnail, services.Localization, services.TitleFormatter.Format(session), theme);
        var duration = (session.EndedAt ?? services.TimeProvider.GetUtcNow()) - session.StartedAt;
        var metaText = $"{session.Peer.Id.Value}  •  {services.CultureFormatter.FormatDate(session.StartedAt)}  •  {services.CultureFormatter.FormatDuration(duration)}";
        var stack = new StackPanel { Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(titleRow);
        stack.Children.Add(new TextBlock
        {
            Text = metaText,
            FontSize = 12.5,
            Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary)
        });
        return stack;
    }

    private static StackPanel BuildTitleWithBadge(
        SessionRecord session,
        ThumbnailReadResult thumbnail,
        ILocalizer localizer,
        string titleText,
        ThemeDefinition theme)
    {
        var badgeText = session.IsActive
            ? localizer[SessionKeys.BadgeActive]
            : localizer[SessionKeys.BadgeVerified];
        var badgeToken = session.IsActive
            ? ThemeToken.SessionActiveIndicator
            : (thumbnail.IsPlaceholder ? ThemeToken.Warning : ThemeToken.Success);
        var badge = new Border
        {
            CornerRadius = new CornerRadius(5),
            Padding = new Thickness(7, 2),
            Background = ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = badgeText,
                FontSize = 10.5,
                FontWeight = FontWeight.Bold,
                Foreground = ThemeBrushMap.Resolve(theme, badgeToken)
            }
        };
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(new TextBlock
        {
            Text = titleText,
            FontSize = 14.5,
            FontWeight = FontWeight.Bold,
            Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary)
        });
        row.Children.Add(badge);
        return row;
    }

    private static StackPanel BuildActions(
        SessionRecord session,
        (DesktopAppServices Services, ThemeDefinition Theme, Action<SessionRecord> OnReconnect, Action<SessionId> OnDelete) ctx)
    {
        var reconnectBtn = new Button
        {
            Content = ctx.Services.Localization[CommonKeys.ActionReconnect],
            Padding = new Thickness(14, 7),
            CornerRadius = new CornerRadius(8),
            FontWeight = FontWeight.SemiBold,
            Background = ThemeBrushMap.Resolve(ctx.Theme, ThemeToken.Primary),
            Foreground = ThemeBrushMap.Resolve(ctx.Theme, ThemeToken.OnPrimary)
        };
        reconnectBtn.Click += (_, _) => ctx.OnReconnect(session);
        var removeBtn = new Button
        {
            Content = VectorIconFactory.Create(LucideIconKind.Trash, 15, ThemeBrushMap.Resolve(ctx.Theme, ThemeToken.TextSecondary)),
            Padding = new Thickness(9, 7),
            CornerRadius = new CornerRadius(8),
            Background = ThemeBrushMap.Resolve(ctx.Theme, ThemeToken.Surface)
        };
        var targetId = session.Id;
        removeBtn.Click += (_, _) => ctx.OnDelete(targetId);
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        panel.Children.Add(reconnectBtn);
        panel.Children.Add(removeBtn);
        return panel;
    }
}

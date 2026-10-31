using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Security.Audit;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Controls;

internal sealed class AuditTrailCard : Border
{
    private readonly DesktopAppServices _services;
    private readonly TextBlock _titleBlock = new() { FontSize = 17, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _descBlock = new() { FontSize = 12.5, TextWrapping = TextWrapping.Wrap };
    private readonly Button _refreshBtn = new() { Padding = new Thickness(12, 7), CornerRadius = new CornerRadius(8) };
    private readonly StackPanel _entriesStack = new() { Spacing = 8 };
    private List<AuditEntry> _entries = [];
    private ILocalizer? _localizer;
    private ThemeDefinition? _theme;

    public AuditTrailCard(DesktopAppServices services)
    {
        ArgumentNullException.ThrowIfNull(services);
        _services = services;
        CornerRadius = new CornerRadius(16);
        Padding = new Thickness(22);
        BorderThickness = new Thickness(1);
        _refreshBtn.Click += async (_, _) => await ReloadAuditAsync().ConfigureAwait(true);
        var root = new StackPanel { Spacing = 12 };
        root.Children.Add(BuildHeaderGrid());
        root.Children.Add(_descBlock);
        root.Children.Add(_entriesStack);
        Child = root;
    }

    public async Task ReloadAuditAsync()
    {
        var all = await _services.AuditLog.ReadAllAsync(CancellationToken.None).ConfigureAwait(true);
        _entries = all.OrderByDescending(e => e.TimestampUtc).Take(12).ToList();
        RebuildRows();
    }

    public void RefreshCard(ILocalizer localizer, ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        ArgumentNullException.ThrowIfNull(theme);
        _localizer = localizer;
        _theme = theme;
        _titleBlock.Text = localizer[SecurityKeys.AuditCardTitle];
        _descBlock.Text = localizer[SecurityKeys.AuditCardDesc];
        _refreshBtn.Content = localizer[SecurityKeys.AuditRefreshAction];
        Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Border);
        _titleBlock.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _descBlock.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        _refreshBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle);
        _refreshBtn.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        RebuildRows();
    }

    private Grid BuildHeaderGrid()
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 12 };
        Grid.SetColumn(_titleBlock, 0);
        Grid.SetColumn(_refreshBtn, 1);
        grid.Children.Add(_titleBlock);
        grid.Children.Add(_refreshBtn);
        return grid;
    }

    private void RebuildRows()
    {
        if (_localizer is null || _theme is null)
        {
            return;
        }

        _entriesStack.Children.Clear();
        if (_entries.Count == 0)
        {
            _entriesStack.Children.Add(new TextBlock
            {
                Text = _localizer[SecurityKeys.AuditEmpty],
                Foreground = ThemeBrushMap.Resolve(_theme, ThemeToken.TextSecondary)
            });
            return;
        }

        foreach (var entry in _entries)
        {
            _entriesStack.Children.Add(BuildAuditRow(entry, _theme));
        }
    }

    private Border BuildAuditRow(AuditEntry entry, ThemeDefinition theme)
    {
        var badgeToken = entry.Action switch
        {
            AuditAction.ConsentDenied or AuditAction.PairingCodeFailed => ThemeToken.Danger,
            AuditAction.PermissionChanged or AuditAction.ConsentRevoked => ThemeToken.Warning,
            _ => ThemeToken.Success
        };
        var icon = VectorIconFactory.Create(LucideIconKind.Shield, 15, ThemeBrushMap.Resolve(theme, badgeToken));
        var actionText = _localizer![ResolveActionKey(entry.Action)];
        var label = new TextBlock
        {
            Text = $"{actionText}  •  {entry.PeerId.Value}",
            FontSize = 13,
            FontWeight = FontWeight.SemiBold,
            TextWrapping = TextWrapping.Wrap,
            Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary),
            VerticalAlignment = VerticalAlignment.Center
        };
        var timeText = new TextBlock
        {
            Text = _services.CultureFormatter.FormatDate(entry.TimestampUtc),
            FontSize = 12,
            Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary),
            VerticalAlignment = VerticalAlignment.Center
        };
        return WrapAuditRow(icon, label, timeText);
    }

    private static RemoteDesk.Domain.LocaleKey ResolveActionKey(AuditAction action) =>
        action switch
        {
            AuditAction.ConsentGranted => SecurityKeys.AuditActionConsentGranted,
            AuditAction.ConsentDenied => SecurityKeys.AuditActionConsentDenied,
            AuditAction.ConsentRevoked => SecurityKeys.AuditActionConsentRevoked,
            AuditAction.SessionStarted => SecurityKeys.AuditActionSessionStarted,
            AuditAction.SessionEnded => SecurityKeys.AuditActionSessionEnded,
            AuditAction.PairingCodeFailed => SecurityKeys.AuditActionPairingFailed,
            AuditAction.PermissionChanged => SecurityKeys.AuditActionPermissionChanged,
            AuditAction.FileTransferred => SecurityKeys.AuditActionFileTransferred,
            _ => SecurityKeys.AuditActionClipboardSynced
        };

    private Border WrapAuditRow(PathIcon icon, TextBlock label, TextBlock timeText)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 10 };
        Grid.SetColumn(icon, 0);
        Grid.SetColumn(label, 1);
        Grid.SetColumn(timeText, 2);
        grid.Children.Add(icon);
        grid.Children.Add(label);
        grid.Children.Add(timeText);
        return new Border
        {
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 8),
            BorderThickness = new Thickness(1),
            Background = ThemeBrushMap.Resolve(_theme!, ThemeToken.SurfaceElevated),
            BorderBrush = ThemeBrushMap.Resolve(_theme!, ThemeToken.Border),
            Child = grid
        };
    }
}

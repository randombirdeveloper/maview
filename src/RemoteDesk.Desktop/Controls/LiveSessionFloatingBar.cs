using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Controls;

internal sealed class LiveSessionFloatingBar : Border
{
    private readonly Action _onToggleFullScreen;
    private readonly Action _onToggleAccess;
    private readonly Action _onToggleDrawer;
    private readonly Action _onDisconnect;
    private readonly Action? _onCad;
    private readonly Action? _onToggleScale;
    private readonly TextBlock _titleText = new() { FontSize = 12.5, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _telemetryText = new() { FontSize = 11.5, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center };
    private readonly Button _toggleAccessBtn = new() { Padding = new Thickness(10, 5), CornerRadius = new CornerRadius(7), Focusable = false };
    private readonly Button _cadBtn = new() { Padding = new Thickness(10, 5), CornerRadius = new CornerRadius(7), Focusable = false };
    private readonly Button _scaleBtn = new() { Padding = new Thickness(10, 5), CornerRadius = new CornerRadius(7), Focusable = false };
    private readonly Button _toggleDrawerBtn = new() { Padding = new Thickness(10, 5), CornerRadius = new CornerRadius(7), Focusable = false };
    private readonly Button _toggleFullscreenBtn = new() { Padding = new Thickness(8, 5), CornerRadius = new CornerRadius(7), Focusable = false };
    private readonly Button _disconnectBtn = new() { Padding = new Thickness(10, 5), CornerRadius = new CornerRadius(7), Focusable = false };
    private readonly PathIcon _fullscreenIcon;
    private readonly Border _telemetryBadge = new() { CornerRadius = new CornerRadius(6), Padding = new Thickness(8, 3), VerticalAlignment = VerticalAlignment.Center };

    public LiveSessionFloatingBar(
        Action onToggleFullScreen,
        Action onToggleAccess,
        Action onToggleDrawer,
        Action onDisconnect,
        Action? onCad = null,
        Action? onToggleScale = null)
    {
        _onToggleFullScreen = onToggleFullScreen;
        _onToggleAccess = onToggleAccess;
        _onToggleDrawer = onToggleDrawer;
        _onDisconnect = onDisconnect;
        _onCad = onCad;
        _onToggleScale = onToggleScale;
        _fullscreenIcon = VectorIconFactory.Create(LucideIconKind.Minimize, 14, Brushes.White);
        CornerRadius = new CornerRadius(10);
        Padding = new Thickness(12, 6);
        BorderThickness = new Thickness(1);
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Top;
        Margin = new Thickness(0, 10, 0, 0);
        MaxWidth = 960;
        IsVisible = false;
        WireButtons();
        BuildHierarchy();
    }

    private void WireButtons()
    {
        _toggleFullscreenBtn.Click += (_, _) => _onToggleFullScreen();
        _toggleAccessBtn.Click += (_, _) => _onToggleAccess();
        _toggleDrawerBtn.Click += (_, _) => _onToggleDrawer();
        _disconnectBtn.Click += (_, _) => _onDisconnect();
        if (_onCad is not null)
        {
            _cadBtn.Click += (_, _) => _onCad();
        }

        if (_onToggleScale is not null)
        {
            _scaleBtn.Click += (_, _) => _onToggleScale();
        }
    }

    private void BuildHierarchy()
    {
        _telemetryBadge.Child = _telemetryText;
        var wrap = new WrapPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        _titleText.Margin = new Thickness(0, 0, 8, 2);
        _telemetryBadge.Margin = new Thickness(0, 0, 8, 2);
        _toggleAccessBtn.Margin = new Thickness(0, 0, 6, 2);
        _cadBtn.Margin = new Thickness(0, 0, 6, 2);
        _scaleBtn.Margin = new Thickness(0, 0, 6, 2);
        _toggleDrawerBtn.Margin = new Thickness(0, 0, 6, 2);
        _toggleFullscreenBtn.Margin = new Thickness(0, 0, 6, 2);
        _disconnectBtn.Margin = new Thickness(0, 0, 0, 2);
        wrap.Children.AddRange([_titleText, _telemetryBadge, _toggleAccessBtn, _cadBtn, _scaleBtn, _toggleDrawerBtn, _toggleFullscreenBtn, _disconnectBtn]);
        Child = wrap;
    }

    public void UpdateInfo(string title, string telemetry, string accessLabel)
    {
        _titleText.Text = title;
        _telemetryText.Text = telemetry;
        _toggleAccessBtn.Content = accessLabel;
    }

    public void RefreshTheme(ThemeDefinition theme, ILocalizer localizer, bool isFullScreen)
    {
        Background = ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated);
        BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Border);
        _titleText.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _telemetryText.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _telemetryBadge.Background = ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle);
        _toggleAccessBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        _toggleAccessBtn.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        ToolTip.SetTip(_toggleAccessBtn, localizer[CommonKeys.LiveToggleControl]);
        _cadBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        _cadBtn.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _cadBtn.Content = "CAD";
        ToolTip.SetTip(_cadBtn, localizer[CommonKeys.LiveActionCad]);
        _scaleBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        _scaleBtn.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _scaleBtn.Content = "Fit / 1:1";
        ToolTip.SetTip(_scaleBtn, localizer[CommonKeys.LiveScaleMode]);
        _toggleDrawerBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        _toggleDrawerBtn.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _toggleDrawerBtn.Content = localizer[CommonKeys.LiveToggleDrawer];
        ToolTip.SetTip(_toggleDrawerBtn, localizer[CommonKeys.LiveToggleDrawer]);
        _toggleFullscreenBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle);
        _toggleFullscreenBtn.Content = _fullscreenIcon;
        _fullscreenIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _disconnectBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Danger);
        _disconnectBtn.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
        _disconnectBtn.Content = localizer[CommonKeys.ActionDisconnect];
        ToolTip.SetTip(_disconnectBtn, localizer[CommonKeys.ActionDisconnect]);
        var fsTooltip = localizer[isFullScreen ? CommonKeys.LiveExitFullScreen : CommonKeys.LiveFullScreen];
        ToolTip.SetTip(_toggleFullscreenBtn, fsTooltip);
        AutomationProperties.SetName(_toggleFullscreenBtn, fsTooltip);
    }
}

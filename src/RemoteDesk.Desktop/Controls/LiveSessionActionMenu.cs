using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using RemoteDesk.Capture;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Input;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Controls;

internal sealed class LiveSessionActionMenu : StackPanel
{
    private readonly ActiveSessionController _controller;
    private readonly Action<string> _onFeedback;
    private readonly Button _cadBtn = new() { Padding = new Thickness(10, 6), CornerRadius = new CornerRadius(8), Focusable = false };
    private readonly Button _winDBtn = new() { Padding = new Thickness(10, 6), CornerRadius = new CornerRadius(8), Focusable = false };
    private readonly Button _lockBtn = new() { Padding = new Thickness(10, 6), CornerRadius = new CornerRadius(8), Focusable = false };
    private readonly Button _qualityBtn = new() { Padding = new Thickness(10, 6), CornerRadius = new CornerRadius(8), Focusable = false };
    private readonly Button _scaleBtn = new() { Padding = new Thickness(10, 6), CornerRadius = new CornerRadius(8), Focusable = false };
    private ILocalizer? _localizer;

    public LiveSessionActionMenu(ActiveSessionController controller, Action<string> onFeedback)
    {
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(onFeedback);
        _controller = controller;
        _onFeedback = onFeedback;
        Orientation = Orientation.Horizontal;
        Spacing = 6;
        VerticalAlignment = VerticalAlignment.Center;
        WireButtons();
        Children.AddRange([_cadBtn, _winDBtn, _lockBtn, _qualityBtn, _scaleBtn]);
    }

    private void WireButtons()
    {
        _cadBtn.Click += async (_, _) => await TriggerActionAsync(SpecialKeyAction.CtrlAltDel, "Ctrl+Alt+Del").ConfigureAwait(true);
        _winDBtn.Click += async (_, _) => await TriggerActionAsync(SpecialKeyAction.WinD, "Win+D").ConfigureAwait(true);
        _lockBtn.Click += async (_, _) => await TriggerActionAsync(SpecialKeyAction.WinL, "Win+L").ConfigureAwait(true);
        _qualityBtn.Click += (_, _) => CycleQuality();
        _scaleBtn.Click += (_, _) => ToggleScale();
    }

    private async Task TriggerActionAsync(SpecialKeyAction action, string name)
    {
        var ok = await _controller.ExecuteSpecialActionAsync(action, CancellationToken.None).ConfigureAwait(true);
        if (ok)
        {
            _onFeedback(name);
        }
    }

    private void CycleQuality()
    {
        var next = _controller.CurrentResolutionProfile switch
        {
            CaptureResolutionProfile.Auto => CaptureResolutionProfile.Native,
            CaptureResolutionProfile.Native => CaptureResolutionProfile.High1080p,
            CaptureResolutionProfile.High1080p => CaptureResolutionProfile.Balanced720p,
            _ => CaptureResolutionProfile.Auto
        };
        _controller.SetResolutionProfile(next);
        if (_localizer is not null)
        {
            UpdateLabels(_localizer);
        }
    }

    private void ToggleScale()
    {
        _controller.ToggleScaleMode();
        if (_localizer is not null)
        {
            UpdateLabels(_localizer);
        }
    }

    public void ApplyLocalization(ILocalizer localizer)
    {
        _localizer = localizer;
        UpdateLabels(localizer);
    }

    private void UpdateLabels(ILocalizer localizer)
    {
        _cadBtn.Content = "Ctrl+Alt+Del";
        ToolTip.SetTip(_cadBtn, localizer[CommonKeys.LiveActionCad]);
        _winDBtn.Content = "Win+D";
        ToolTip.SetTip(_winDBtn, localizer[CommonKeys.LiveActionWinD]);
        _lockBtn.Content = "Win+L";
        ToolTip.SetTip(_lockBtn, localizer[CommonKeys.LiveActionWinL]);
        _qualityBtn.Content = ResolveQualityText(localizer, _controller.CurrentResolutionProfile);
        ToolTip.SetTip(_qualityBtn, localizer[CommonKeys.LiveQualityProfile]);
        _scaleBtn.Content = localizer[_controller.IsOriginalScaleEnabled ? CommonKeys.LiveScaleOriginal : CommonKeys.LiveScaleFit];
        ToolTip.SetTip(_scaleBtn, localizer[CommonKeys.LiveScaleMode]);
    }

    private static string ResolveQualityText(ILocalizer localizer, CaptureResolutionProfile profile) => profile switch
    {
        CaptureResolutionProfile.Native => localizer[CommonKeys.LiveQualityNative],
        CaptureResolutionProfile.High1080p => localizer[CommonKeys.LiveQuality1080p],
        CaptureResolutionProfile.Balanced720p => localizer[CommonKeys.LiveQuality720p],
        _ => localizer[CommonKeys.LiveQualityAuto]
    };

    public void ApplyTheme(ThemeDefinition theme)
    {
        var bg = ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated);
        var fg = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        var accentBg = ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle);
        var accentFg = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);

        _cadBtn.Background = bg;
        _cadBtn.Foreground = fg;
        _winDBtn.Background = bg;
        _winDBtn.Foreground = fg;
        _lockBtn.Background = bg;
        _lockBtn.Foreground = fg;
        _qualityBtn.Background = accentBg;
        _qualityBtn.Foreground = accentFg;
        _scaleBtn.Background = bg;
        _scaleBtn.Foreground = fg;
    }
}

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Domain;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Controls;

internal sealed class HostIdentityCard : Border
{
    private readonly ActiveSessionController _controller;
    private readonly UserPreferencesStore _preferences;
    private readonly Border _idBox = new() { CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 10), BorderThickness = new Thickness(1.5) };
    private readonly Border _codeBox = new() { CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 10), BorderThickness = new Thickness(1.5) };
    private readonly TextBlock _hostTitle = new() { FontSize = 19, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _hostSubtitle = new() { FontSize = 12.5, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _peerIdLabel = new() { FontSize = 11, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _peerIdValue = new() { FontSize = 20, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.NoWrap };
    private readonly TextBlock _codeLabel = new() { FontSize = 11, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _codeValue = new() { FontSize = 18, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.NoWrap };
    private readonly TextBlock _codeExpiresText = new() { FontSize = 11, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _copyIdLabel = new() { FontSize = 12, FontWeight = FontWeight.SemiBold };
    private readonly TextBlock _revealLabel = new() { FontSize = 12, FontWeight = FontWeight.SemiBold };
    private readonly PathIcon _copyIdIcon;
    private readonly PathIcon _eyeIcon;
    private readonly PathIcon _refreshIcon;
    private readonly Button _copyIdBtn = new() { Padding = new Thickness(10, 6), CornerRadius = new CornerRadius(8) };
    private readonly Button _revealBtn = new() { Padding = new Thickness(10, 6), CornerRadius = new CornerRadius(8) };
    private readonly Button _refreshBtn = new() { Padding = new Thickness(9, 6), CornerRadius = new CornerRadius(8) };
    private readonly StyledCheckBox _fullControlCheck;
    private readonly StyledCheckBox _fileTransferCheck;
    private readonly StyledCheckBox _clipboardCheck;
    private bool _isPasswordVisible = true;
    private bool _idCopied;
    private ILocalizer? _localizer;

    public HostIdentityCard(ActiveSessionController controller, UserPreferencesStore preferences)
    {
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(preferences);
        _controller = controller;
        _preferences = preferences;
        _peerIdValue.Text = controller.LocalPeerId.Value;
        CornerRadius = new CornerRadius(16);
        Padding = new Thickness(20);
        BorderThickness = new Thickness(1);
        _copyIdIcon = VectorIconFactory.Create(LucideIconKind.Copy, 14, Brushes.White);
        _eyeIcon = VectorIconFactory.Create(LucideIconKind.EyeOff, 14, Brushes.White);
        _refreshIcon = VectorIconFactory.Create(LucideIconKind.Refresh, 14, Brushes.White);
        _fullControlCheck = CreateBoundCheck(preferences, CommonKeys.OptionFullControl, true);
        _fileTransferCheck = CreateBoundCheck(preferences, CommonKeys.OptionFileTransfer, true);
        _clipboardCheck = CreateBoundCheck(preferences, CommonKeys.OptionClipboardSync, true);
        SyncPasswordText();
        WireButtons();
        Child = BuildHostStack();
    }

    public void SyncPasswordText()
    {
        var formatted = $"Mvw-{_controller.CurrentPairingCode.Value}";
        _codeValue.Text = _isPasswordVisible ? formatted : "••••••••••";
        _eyeIcon.Data = VectorIconFactory.Create(
            _isPasswordVisible ? LucideIconKind.EyeOff : LucideIconKind.Eye,
            14,
            Brushes.White).Data;
        _fullControlCheck.SetChecked(_preferences.GetFlag(CommonKeys.OptionFullControl, true));
        _fileTransferCheck.SetChecked(_preferences.GetFlag(CommonKeys.OptionFileTransfer, true));
        _clipboardCheck.SetChecked(_preferences.GetFlag(CommonKeys.OptionClipboardSync, true));
    }

    public void ApplyLocalization(ILocalizer localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        _localizer = localizer;
        _hostTitle.Text = localizer[CommonKeys.HostTitle];
        _hostSubtitle.Text = localizer[CommonKeys.HostSubtitle];
        _peerIdLabel.Text = localizer[CommonKeys.HostPeerId];
        _codeLabel.Text = localizer[CommonKeys.HostPairingCode];
        _codeExpiresText.Text = localizer[CommonKeys.HostCodeExpires];
        _copyIdLabel.Text = localizer[_idCopied ? CommonKeys.HostCopied : CommonKeys.HostCopy];
        _revealLabel.Text = localizer[_isPasswordVisible ? CommonKeys.HostHidePassword : CommonKeys.HostShowPassword];
        ToolTip.SetTip(_refreshBtn, localizer[CommonKeys.HostRegenerate]);
        _fullControlCheck.SetLabel(localizer[CommonKeys.OptionFullControl]);
        _fileTransferCheck.SetLabel(localizer[CommonKeys.OptionFileTransfer]);
        _clipboardCheck.SetLabel(localizer[CommonKeys.OptionClipboardSync]);
    }

    public void ApplyTheme(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        StyleBoxes(theme);
        StyleTextAndButtons(theme);
        _fullControlCheck.ApplyTheme(theme);
        _fileTransferCheck.ApplyTheme(theme);
        _clipboardCheck.ApplyTheme(theme);
    }

    private static StyledCheckBox CreateBoundCheck(UserPreferencesStore preferences, LocaleKey key, bool fallback) =>
        new(preferences.GetFlag(key, fallback), val => preferences.SetFlag(key, val));

    private void WireButtons()
    {
        var copyRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        copyRow.Children.Add(_copyIdIcon);
        copyRow.Children.Add(_copyIdLabel);
        _copyIdBtn.Content = copyRow;
        _copyIdBtn.Click += async (_, _) => await CopyLocalIdAsync().ConfigureAwait(true);
        var revealRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        revealRow.Children.Add(_eyeIcon);
        revealRow.Children.Add(_revealLabel);
        _revealBtn.Content = revealRow;
        _revealBtn.Click += (_, _) => TogglePasswordVisibility();
        _refreshBtn.Content = _refreshIcon;
        _refreshBtn.Click += (_, _) =>
        {
            _controller.RotateLocalPairingCode();
            SyncPasswordText();
        };
    }

    private StackPanel BuildHostStack()
    {
        _idBox.Child = BuildIdBoxGrid();
        _codeBox.Child = BuildPasswordBoxGrid();
        var stack = new StackPanel { Spacing = 12 };
        stack.Children.Add(_hostTitle);
        stack.Children.Add(_hostSubtitle);
        stack.Children.Add(_idBox);
        stack.Children.Add(_codeBox);
        stack.Children.Add(_fullControlCheck);
        stack.Children.Add(_fileTransferCheck);
        stack.Children.Add(_clipboardCheck);
        return stack;
    }

    private Grid BuildIdBoxGrid()
    {
        var left = new StackPanel { Spacing = 4 };
        left.Children.Add(_peerIdLabel);
        left.Children.Add(_peerIdValue);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 10 };
        Grid.SetColumn(left, 0);
        Grid.SetColumn(_copyIdBtn, 1);
        grid.Children.Add(left);
        grid.Children.Add(_copyIdBtn);
        return grid;
    }

    private Grid BuildPasswordBoxGrid()
    {
        var left = new StackPanel { Spacing = 3 };
        left.Children.Add(_codeLabel);
        left.Children.Add(_codeValue);
        left.Children.Add(_codeExpiresText);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        actions.Children.Add(_revealBtn);
        actions.Children.Add(_refreshBtn);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 10 };
        Grid.SetColumn(left, 0);
        Grid.SetColumn(actions, 1);
        grid.Children.Add(left);
        grid.Children.Add(actions);
        return grid;
    }

    private void StyleBoxes(ThemeDefinition theme)
    {
        Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Border);
        _idBox.Background = ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated);
        _idBox.BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _codeBox.Background = ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated);
        _codeBox.BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Border);
    }

    private void StyleTextAndButtons(ThemeDefinition theme)
    {
        var primaryText = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        var secondaryText = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        var accent = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        var subtle = ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle);
        _hostTitle.Foreground = primaryText;
        _hostSubtitle.Foreground = secondaryText;
        _peerIdValue.Foreground = accent;
        _codeValue.Foreground = primaryText;
        _peerIdLabel.Foreground = secondaryText;
        _codeLabel.Foreground = secondaryText;
        _codeExpiresText.Foreground = secondaryText;
        _copyIdBtn.Background = subtle;
        _copyIdIcon.Foreground = accent;
        _copyIdLabel.Foreground = accent;
        _revealBtn.Background = subtle;
        _eyeIcon.Foreground = accent;
        _revealLabel.Foreground = accent;
        _refreshBtn.Background = subtle;
        _refreshIcon.Foreground = accent;
    }

    private async Task CopyLocalIdAsync()
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel?.Clipboard is not null)
        {
            await topLevel.Clipboard.SetTextAsync(_controller.LocalPeerId.Value).ConfigureAwait(true);
        }

        _idCopied = true;
        if (_localizer is not null)
        {
            _copyIdLabel.Text = _localizer[CommonKeys.HostCopied];
        }
    }

    private void TogglePasswordVisibility()
    {
        _isPasswordVisible = !_isPasswordVisible;
        SyncPasswordText();
        if (_localizer is not null)
        {
            _revealLabel.Text = _localizer[_isPasswordVisible ? CommonKeys.HostHidePassword : CommonKeys.HostShowPassword];
        }
    }
}

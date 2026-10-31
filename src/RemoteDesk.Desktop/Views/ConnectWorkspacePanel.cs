using System.Globalization;
using System.Security.Cryptography;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Controls;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Views;

internal sealed class ConnectWorkspacePanel : Grid
{
    private const string LocalMaviewId = "482 910 337";
    private readonly Border _hostCard = new() { CornerRadius = new CornerRadius(14), Padding = new Thickness(24), BorderThickness = new Thickness(1) };
    private readonly Border _remoteCard = new() { CornerRadius = new CornerRadius(14), Padding = new Thickness(24), BorderThickness = new Thickness(1) };
    private readonly Border _idBox = new() { CornerRadius = new CornerRadius(10), Padding = new Thickness(16, 12), BorderThickness = new Thickness(1.5) };
    private readonly Border _codeBox = new() { CornerRadius = new CornerRadius(10), Padding = new Thickness(16, 12), BorderThickness = new Thickness(1.5) };
    private readonly TextBlock _hostTitle = new() { FontSize = 20, FontWeight = FontWeight.Bold };
    private readonly TextBlock _hostSubtitle = new() { FontSize = 13, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _remoteTitle = new() { FontSize = 20, FontWeight = FontWeight.Bold };
    private readonly TextBlock _remoteSubtitle = new() { FontSize = 13, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _peerIdLabel = new() { FontSize = 11, FontWeight = FontWeight.Bold };
    private readonly TextBlock _peerIdValue = new() { Text = LocalMaviewId, FontSize = 26, FontWeight = FontWeight.Bold };
    private readonly TextBlock _codeLabel = new() { FontSize = 11, FontWeight = FontWeight.Bold };
    private readonly TextBlock _codeValue = new() { FontSize = 22, FontWeight = FontWeight.Bold };
    private readonly TextBlock _copyIdLabel = new() { FontSize = 12, FontWeight = FontWeight.SemiBold };
    private readonly TextBlock _revealLabel = new() { FontSize = 12, FontWeight = FontWeight.SemiBold };
    private readonly TextBlock _connectLabel = new() { FontSize = 15, FontWeight = FontWeight.Bold };
    private readonly PathIcon _copyIdIcon;
    private readonly PathIcon _eyeIcon;
    private readonly PathIcon _refreshIcon;
    private readonly PathIcon _connectIcon;
    private readonly Button _copyIdBtn = new() { Padding = new Thickness(10, 6), CornerRadius = new CornerRadius(6) };
    private readonly Button _revealBtn = new() { Padding = new Thickness(10, 6), CornerRadius = new CornerRadius(6) };
    private readonly Button _refreshBtn = new() { Padding = new Thickness(10, 6), CornerRadius = new CornerRadius(6) };
    private readonly Button _connectBtn = new() { Padding = new Thickness(18, 12), CornerRadius = new CornerRadius(10), HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly StyledTextInput _peerInput = new(LucideIconKind.Monitor, "739 104 825");
    private readonly StyledTextInput _codeInput = new(LucideIconKind.Key, "Mvw-841920");
    private readonly StyledCheckBox _fullControlCheck = new(initialChecked: true);
    private readonly StyledCheckBox _fileTransferCheck = new(initialChecked: true);
    private readonly StyledCheckBox _clipboardCheck = new(initialChecked: true);
    private readonly StyledCheckBox _thumbnailCheck = new(initialChecked: true);
    private readonly StyledCheckBox _unattendedCheck = new(initialChecked: false);
    private string _rawPassword = string.Empty;
    private bool _isPasswordVisible = true;
    private bool _idCopied;
    private ILocalizer? _localizer;

    public ConnectWorkspacePanel(Action<string> onConnectRequested)
    {
        ArgumentNullException.ThrowIfNull(onConnectRequested);
        ColumnDefinitions = new ColumnDefinitions("*,*");
        ColumnSpacing = 22;
        _copyIdIcon = VectorIconFactory.Create(LucideIconKind.Copy, 14, Brushes.White);
        _eyeIcon = VectorIconFactory.Create(LucideIconKind.Eye, 14, Brushes.White);
        _refreshIcon = VectorIconFactory.Create(LucideIconKind.Refresh, 14, Brushes.White);
        _connectIcon = VectorIconFactory.Create(LucideIconKind.Link, 16, Brushes.White);
        RegeneratePassword();
        WireButtons(onConnectRequested);
        _hostCard.Child = BuildHostStack();
        _remoteCard.Child = BuildRemoteStack();
        Grid.SetColumn(_hostCard, 0);
        Grid.SetColumn(_remoteCard, 1);
        Children.Add(_hostCard);
        Children.Add(_remoteCard);
    }

    public void ApplyLocalization(ILocalizer localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        _localizer = localizer;
        ApplyHostLocalization(localizer);
        ApplyRemoteLocalization(localizer);
    }

    public void ApplyTheme(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        StyleContainers(theme);
        StyleButtonsAndText(theme);
        _peerInput.ApplyTheme(theme);
        _codeInput.ApplyTheme(theme);
        _fullControlCheck.ApplyTheme(theme);
        _fileTransferCheck.ApplyTheme(theme);
        _clipboardCheck.ApplyTheme(theme);
        _thumbnailCheck.ApplyTheme(theme);
        _unattendedCheck.ApplyTheme(theme);
    }

    private void WireButtons(Action<string> onConnectRequested)
    {
        var copyRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        copyRow.Children.Add(_copyIdIcon);
        copyRow.Children.Add(_copyIdLabel);
        _copyIdBtn.Content = copyRow;
        _copyIdBtn.Click += async (_, _) => await CopyLocalIdAsync();
        var revealRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        revealRow.Children.Add(_eyeIcon);
        revealRow.Children.Add(_revealLabel);
        _revealBtn.Content = revealRow;
        _revealBtn.Click += (_, _) => TogglePasswordVisibility();
        _refreshBtn.Content = _refreshIcon;
        _refreshBtn.Click += (_, _) => RegeneratePassword();
        _connectBtn.Click += (_, _) => onConnectRequested(_peerInput.Text);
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
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        Grid.SetColumn(left, 0);
        Grid.SetColumn(_copyIdBtn, 1);
        grid.Children.Add(left);
        grid.Children.Add(_copyIdBtn);
        return grid;
    }

    private Grid BuildPasswordBoxGrid()
    {
        var left = new StackPanel { Spacing = 4 };
        left.Children.Add(_codeLabel);
        left.Children.Add(_codeValue);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        actions.Children.Add(_revealBtn);
        actions.Children.Add(_refreshBtn);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        Grid.SetColumn(left, 0);
        Grid.SetColumn(actions, 1);
        grid.Children.Add(left);
        grid.Children.Add(actions);
        return grid;
    }

    private StackPanel BuildRemoteStack()
    {
        var btnContent = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, HorizontalAlignment = HorizontalAlignment.Center };
        btnContent.Children.Add(_connectIcon);
        btnContent.Children.Add(_connectLabel);
        _connectBtn.Content = btnContent;
        var stack = new StackPanel { Spacing = 12 };
        stack.Children.Add(_remoteTitle);
        stack.Children.Add(_remoteSubtitle);
        stack.Children.Add(_peerInput);
        stack.Children.Add(_codeInput);
        stack.Children.Add(_thumbnailCheck);
        stack.Children.Add(_unattendedCheck);
        stack.Children.Add(_connectBtn);
        return stack;
    }

    private void ApplyHostLocalization(ILocalizer localizer)
    {
        _hostTitle.Text = localizer[CommonKeys.HostTitle];
        _hostSubtitle.Text = localizer[CommonKeys.HostSubtitle];
        _peerIdLabel.Text = localizer[CommonKeys.HostPeerId];
        _codeLabel.Text = localizer[CommonKeys.HostPairingCode];
        _copyIdLabel.Text = localizer[_idCopied ? CommonKeys.HostCopied : CommonKeys.HostCopy];
        _revealLabel.Text = localizer[_isPasswordVisible ? CommonKeys.HostHidePassword : CommonKeys.HostShowPassword];
        _fullControlCheck.SetLabel(localizer[CommonKeys.OptionFullControl]);
        _fileTransferCheck.SetLabel(localizer[CommonKeys.OptionFileTransfer]);
        _clipboardCheck.SetLabel(localizer[CommonKeys.OptionClipboardSync]);
    }

    private void ApplyRemoteLocalization(ILocalizer localizer)
    {
        _remoteTitle.Text = localizer[CommonKeys.RemoteTitle];
        _remoteSubtitle.Text = localizer[CommonKeys.RemoteSubtitle];
        _peerInput.ConfigureText(localizer[CommonKeys.RemotePeerInput], localizer[CommonKeys.RemotePeerPlaceholder]);
        _codeInput.ConfigureText(localizer[CommonKeys.RemoteCodeInput], localizer[CommonKeys.RemoteCodePlaceholder]);
        _thumbnailCheck.SetLabel(localizer[CommonKeys.OptionCaptureThumbnail]);
        _unattendedCheck.SetLabel(localizer[CommonKeys.OptionUnattended]);
        _connectLabel.Text = localizer[CommonKeys.ActionConnect];
    }

    private void StyleContainers(ThemeDefinition theme)
    {
        var surface = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        var elevated = ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated);
        var border = ThemeBrushMap.Resolve(theme, ThemeToken.Border);
        _hostCard.Background = surface;
        _hostCard.BorderBrush = border;
        _remoteCard.Background = surface;
        _remoteCard.BorderBrush = border;
        _idBox.Background = elevated;
        _idBox.BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _codeBox.Background = elevated;
        _codeBox.BorderBrush = border;
    }

    private void StyleButtonsAndText(ThemeDefinition theme)
    {
        var primaryText = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        var secondaryText = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        var accent = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        var subtle = ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle);
        _hostTitle.Foreground = primaryText;
        _remoteTitle.Foreground = primaryText;
        _hostSubtitle.Foreground = secondaryText;
        _remoteSubtitle.Foreground = secondaryText;
        _peerIdValue.Foreground = accent;
        _codeValue.Foreground = primaryText;
        _peerIdLabel.Foreground = secondaryText;
        _codeLabel.Foreground = secondaryText;
        StyleActionButtons(theme, accent, subtle);
    }

    private void StyleActionButtons(ThemeDefinition theme, IBrush accent, IBrush subtle)
    {
        _copyIdBtn.Background = subtle;
        _copyIdIcon.Foreground = accent;
        _copyIdLabel.Foreground = accent;
        _revealBtn.Background = subtle;
        _eyeIcon.Foreground = accent;
        _revealLabel.Foreground = accent;
        _refreshBtn.Background = subtle;
        _refreshIcon.Foreground = accent;
        _connectBtn.Background = accent;
        var onPrimary = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
        _connectIcon.Foreground = onPrimary;
        _connectLabel.Foreground = onPrimary;
    }

    private async Task CopyLocalIdAsync()
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel?.Clipboard is not null)
        {
            await topLevel.Clipboard.SetTextAsync(LocalMaviewId).ConfigureAwait(true);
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
        _codeValue.Text = _isPasswordVisible ? _rawPassword : "••••••••••";
        if (_localizer is not null)
        {
            _revealLabel.Text = _localizer[_isPasswordVisible ? CommonKeys.HostHidePassword : CommonKeys.HostShowPassword];
        }
    }

    private void RegeneratePassword()
    {
        var num = RandomNumberGenerator.GetInt32(100_000, 1_000_000);
        _rawPassword = string.Create(CultureInfo.InvariantCulture, $"Mvw-{num:D6}");
        _codeValue.Text = _isPasswordVisible ? _rawPassword : "••••••••••";
    }
}

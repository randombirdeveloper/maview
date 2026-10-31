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
    private readonly Border _hostCard = new() { CornerRadius = new CornerRadius(12), Padding = new Thickness(22), BorderThickness = new Thickness(1) };
    private readonly Border _remoteCard = new() { CornerRadius = new CornerRadius(12), Padding = new Thickness(22), BorderThickness = new Thickness(1) };
    private readonly Border _idBox = new() { CornerRadius = new CornerRadius(8), Padding = new Thickness(14, 10), BorderThickness = new Thickness(1) };
    private readonly Border _codeBox = new() { CornerRadius = new CornerRadius(8), Padding = new Thickness(14, 10), BorderThickness = new Thickness(1) };
    private readonly TextBlock _hostTitle = new() { FontSize = 18, FontWeight = FontWeight.Bold };
    private readonly TextBlock _remoteTitle = new() { FontSize = 18, FontWeight = FontWeight.Bold };
    private readonly TextBlock _peerIdLabel = new() { FontSize = 12, FontWeight = FontWeight.SemiBold };
    private readonly TextBlock _peerIdValue = new() { Text = "482 910 337", FontSize = 22, FontWeight = FontWeight.Bold };
    private readonly TextBlock _codeLabel = new() { FontSize = 12, FontWeight = FontWeight.SemiBold };
    private readonly TextBlock _codeValue = new() { FontSize = 20, FontWeight = FontWeight.Bold };
    private readonly PathIcon _refreshIcon;
    private readonly PathIcon _connectIcon;
    private readonly Button _refreshBtn = new() { Padding = new Thickness(10, 6), CornerRadius = new CornerRadius(6) };
    private readonly Button _connectBtn = new() { Padding = new Thickness(18, 12), CornerRadius = new CornerRadius(8), HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly TextBlock _connectLabel = new() { FontSize = 14, FontWeight = FontWeight.Bold };
    private readonly StyledTextInput _peerInput = new(LucideIconKind.Monitor, "739104825");
    private readonly StyledTextInput _codeInput = new(LucideIconKind.Key, "841920");
    private readonly StyledCheckBox _fullControlCheck = new(initialChecked: true);
    private readonly StyledCheckBox _fileTransferCheck = new(initialChecked: true);
    private readonly StyledCheckBox _thumbnailCheck = new(initialChecked: true);
    private readonly StyledCheckBox _unattendedCheck = new(initialChecked: false);

    public ConnectWorkspacePanel(Action<string> onConnectRequested)
    {
        ArgumentNullException.ThrowIfNull(onConnectRequested);
        ColumnDefinitions = new ColumnDefinitions("*,*");
        ColumnSpacing = 20;
        _refreshIcon = VectorIconFactory.Create(LucideIconKind.Refresh, 15, Brushes.White);
        _connectIcon = VectorIconFactory.Create(LucideIconKind.Link, 16, Brushes.White);
        RegeneratePairingCode();
        _refreshBtn.Content = _refreshIcon;
        _refreshBtn.Click += (_, _) => RegeneratePairingCode();
        _connectBtn.Click += (_, _) => onConnectRequested(_peerInput.Text);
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
        _hostTitle.Text = localizer[CommonKeys.HostTitle];
        _peerIdLabel.Text = localizer[CommonKeys.HostPeerId];
        _codeLabel.Text = localizer[CommonKeys.HostPairingCode];
        _remoteTitle.Text = localizer[CommonKeys.RemoteTitle];
        _peerInput.ConfigureText(localizer[CommonKeys.RemotePeerInput], localizer[CommonKeys.RemotePeerPlaceholder]);
        _codeInput.ConfigureText(localizer[CommonKeys.RemoteCodeInput], localizer[CommonKeys.RemoteCodePlaceholder]);
        _fullControlCheck.SetLabel(localizer[CommonKeys.OptionFullControl]);
        _fileTransferCheck.SetLabel(localizer[CommonKeys.OptionFileTransfer]);
        _thumbnailCheck.SetLabel(localizer[CommonKeys.OptionCaptureThumbnail]);
        _unattendedCheck.SetLabel(localizer[CommonKeys.OptionUnattended]);
        _connectLabel.Text = localizer[CommonKeys.ActionConnect];
    }

    public void ApplyTheme(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        StyleCardsAndBoxes(theme);
        StyleTypography(theme);
        _peerInput.ApplyTheme(theme);
        _codeInput.ApplyTheme(theme);
        _fullControlCheck.ApplyTheme(theme);
        _fileTransferCheck.ApplyTheme(theme);
        _thumbnailCheck.ApplyTheme(theme);
        _unattendedCheck.ApplyTheme(theme);
    }

    private StackPanel BuildHostStack()
    {
        var idStack = new StackPanel { Spacing = 4 };
        idStack.Children.Add(_peerIdLabel);
        idStack.Children.Add(_peerIdValue);
        _idBox.Child = idStack;
        _codeBox.Child = BuildCodeRow();
        var stack = new StackPanel { Spacing = 12 };
        stack.Children.Add(_hostTitle);
        stack.Children.Add(_idBox);
        stack.Children.Add(_codeBox);
        stack.Children.Add(_fullControlCheck);
        stack.Children.Add(_fileTransferCheck);
        stack.Children.Add(_thumbnailCheck);
        return stack;
    }

    private Grid BuildCodeRow()
    {
        var left = new StackPanel { Spacing = 4 };
        left.Children.Add(_codeLabel);
        left.Children.Add(_codeValue);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        Grid.SetColumn(left, 0);
        Grid.SetColumn(_refreshBtn, 1);
        grid.Children.Add(left);
        grid.Children.Add(_refreshBtn);
        return grid;
    }

    private StackPanel BuildRemoteStack()
    {
        var btnContent = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        btnContent.Children.Add(_connectIcon);
        btnContent.Children.Add(_connectLabel);
        _connectBtn.Content = btnContent;
        var stack = new StackPanel { Spacing = 14 };
        stack.Children.Add(_remoteTitle);
        stack.Children.Add(_peerInput);
        stack.Children.Add(_codeInput);
        stack.Children.Add(_unattendedCheck);
        stack.Children.Add(_connectBtn);
        return stack;
    }

    private void StyleCardsAndBoxes(ThemeDefinition theme)
    {
        var surface = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        var elevated = ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated);
        var border = ThemeBrushMap.Resolve(theme, ThemeToken.Border);
        _hostCard.Background = surface;
        _hostCard.BorderBrush = border;
        _remoteCard.Background = surface;
        _remoteCard.BorderBrush = border;
        _idBox.Background = elevated;
        _idBox.BorderBrush = border;
        _codeBox.Background = elevated;
        _codeBox.BorderBrush = border;
        _refreshBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle);
        _refreshIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _connectBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _connectIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
        _connectLabel.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
    }

    private void StyleTypography(ThemeDefinition theme)
    {
        var primaryText = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        var secondaryText = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        _hostTitle.Foreground = primaryText;
        _remoteTitle.Foreground = primaryText;
        _peerIdValue.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _codeValue.Foreground = primaryText;
        _peerIdLabel.Foreground = secondaryText;
        _codeLabel.Foreground = secondaryText;
    }

    private void RegeneratePairingCode()
    {
        var num = RandomNumberGenerator.GetInt32(100_000, 1_000_000);
        _codeValue.Text = num.ToString("D6", CultureInfo.InvariantCulture);
    }
}

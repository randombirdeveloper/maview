using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Controls;

internal sealed class CustomModalOverlay : Border
{
    private readonly Border _dialogCard = new()
    {
        Width = 480,
        CornerRadius = new CornerRadius(14),
        BorderThickness = new Thickness(1.5),
        Padding = new Thickness(24),
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center
    };

    private readonly PathIcon _headerIcon;
    private readonly PathIcon _closeIcon;
    private readonly PathIcon _acceptIcon;
    private readonly TextBlock _titleBlock = new() { FontSize = 18, FontWeight = FontWeight.Bold };
    private readonly TextBlock _bodyBlock = new() { FontSize = 14, TextWrapping = TextWrapping.Wrap };
    private readonly StyledCheckBox _modalControlCheck = new(initialChecked: true);
    private readonly StyledCheckBox _modalTransferCheck = new(initialChecked: false);
    private readonly Button _acceptBtn = new() { Padding = new Thickness(18, 10), CornerRadius = new CornerRadius(8) };
    private readonly Button _declineBtn = new() { Padding = new Thickness(18, 10), CornerRadius = new CornerRadius(8) };
    private readonly Button _closeBtn = new() { Padding = new Thickness(8), CornerRadius = new CornerRadius(6) };
    private readonly TextBlock _acceptLabel = new() { FontWeight = FontWeight.SemiBold };

    public CustomModalOverlay()
    {
        IsVisible = false;
        _headerIcon = VectorIconFactory.Create(LucideIconKind.UserCheck, 22, Brushes.White);
        _closeIcon = VectorIconFactory.Create(LucideIconKind.Close, 16, Brushes.White);
        _acceptIcon = VectorIconFactory.Create(LucideIconKind.Check, 16, Brushes.White);
        _closeBtn.Content = _closeIcon;
        _closeBtn.Click += (_, _) => Hide();
        _acceptBtn.Click += (_, _) => Hide();
        _declineBtn.Click += (_, _) => Hide();
        _dialogCard.Child = BuildDialogStack();
        Child = _dialogCard;
    }

    public void ShowModal(string title, string message)
    {
        _titleBlock.Text = title;
        _bodyBlock.Text = message;
        IsVisible = true;
    }

    public void Hide() => IsVisible = false;

    public void ApplyLocalization(ILocalizer localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        _modalControlCheck.SetLabel(localizer[CommonKeys.OptionFullControl]);
        _modalTransferCheck.SetLabel(localizer[CommonKeys.OptionFileTransfer]);
        _acceptLabel.Text = localizer[CommonKeys.ActionAccept];
        _declineBtn.Content = localizer[CommonKeys.ActionDecline];
    }

    public void ApplyTheme(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        var bg = theme.GetColor(ThemeToken.Background);
        Background = new SolidColorBrush(new Color(215, bg.Red, bg.Green, bg.Blue));
        _dialogCard.Background = ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated);
        _dialogCard.BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _headerIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _closeIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        _closeBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        _titleBlock.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _bodyBlock.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        _modalControlCheck.ApplyTheme(theme);
        _modalTransferCheck.ApplyTheme(theme);
        StyleButtons(theme);
    }

    private StackPanel BuildDialogStack()
    {
        var stack = new StackPanel { Spacing = 16 };
        stack.Children.Add(BuildHeaderGrid());
        stack.Children.Add(_bodyBlock);
        stack.Children.Add(_modalControlCheck);
        stack.Children.Add(_modalTransferCheck);
        stack.Children.Add(BuildFooterButtons());
        return stack;
    }

    private Grid BuildHeaderGrid()
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 12 };
        Grid.SetColumn(_headerIcon, 0);
        Grid.SetColumn(_titleBlock, 1);
        Grid.SetColumn(_closeBtn, 2);
        grid.Children.Add(_headerIcon);
        grid.Children.Add(_titleBlock);
        grid.Children.Add(_closeBtn);
        return grid;
    }

    private StackPanel BuildFooterButtons()
    {
        var acceptRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        acceptRow.Children.Add(_acceptIcon);
        acceptRow.Children.Add(_acceptLabel);
        _acceptBtn.Content = acceptRow;
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        row.Children.Add(_declineBtn);
        row.Children.Add(_acceptBtn);
        return row;
    }

    private void StyleButtons(ThemeDefinition theme)
    {
        _acceptBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _acceptLabel.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
        _acceptIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
        _declineBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        _declineBtn.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
    }
}

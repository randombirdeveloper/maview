using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Domain;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Security.Consent;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Controls;

internal sealed class CustomModalOverlay : Border
{
    private readonly Border _dialogCard = new()
    {
        MaxWidth = 500,
        Margin = new Thickness(24),
        CornerRadius = new CornerRadius(16),
        BorderThickness = new Thickness(1.5),
        Padding = new Thickness(26),
        HorizontalAlignment = HorizontalAlignment.Stretch,
        VerticalAlignment = VerticalAlignment.Center
    };

    private readonly Border _iconBadge = new()
    {
        Width = 42,
        Height = 42,
        CornerRadius = new CornerRadius(12),
        VerticalAlignment = VerticalAlignment.Center
    };

    private readonly PathIcon _headerIcon;
    private readonly PathIcon _closeIcon;
    private readonly PathIcon _acceptIcon;
    private readonly TextBlock _titleBlock = new() { FontSize = 19, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _bodyBlock = new() { FontSize = 14, TextWrapping = TextWrapping.Wrap };
    private readonly StyledCheckBox _modalControlCheck = new(initialChecked: true);
    private readonly StyledCheckBox _modalTransferCheck = new(initialChecked: true);
    private readonly Button _acceptBtn = new() { Padding = new Thickness(20, 10), CornerRadius = new CornerRadius(10) };
    private readonly Button _declineBtn = new() { Padding = new Thickness(20, 10), CornerRadius = new CornerRadius(10) };
    private readonly Button _closeBtn = new() { Padding = new Thickness(8), CornerRadius = new CornerRadius(8) };
    private readonly TextBlock _acceptLabel = new() { FontWeight = FontWeight.Bold };
    private TaskCompletionSource<ConsentDecision>? _pendingConsent;
    private Action<bool>? _onTransferPermissionDecided;

    public CustomModalOverlay()
    {
        IsVisible = false;
        _headerIcon = VectorIconFactory.Create(LucideIconKind.UserCheck, 22, Brushes.White);
        _closeIcon = VectorIconFactory.Create(LucideIconKind.Close, 16, Brushes.White);
        _acceptIcon = VectorIconFactory.Create(LucideIconKind.Check, 16, Brushes.White);
        _iconBadge.Child = _headerIcon;
        _closeBtn.Content = _closeIcon;
        _closeBtn.Click += (_, _) => CompleteConsent(isGranted: false);
        _acceptBtn.Click += (_, _) => CompleteConsent(isGranted: true);
        _declineBtn.Click += (_, _) => CompleteConsent(isGranted: false);
        _dialogCard.Child = BuildDialogStack();
        Child = new ScrollViewer
        {
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            Content = _dialogCard
        };
    }

    public Task<ConsentDecision> RequestConsentAsync(
        ConsentPrompt prompt,
        ILocalizer localizer,
        Action<bool>? onTransferPermissionDecided = null)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        ArgumentNullException.ThrowIfNull(localizer);
        _pendingConsent?.TrySetResult(new ConsentDecision(false, SessionAccessLevel.None, DateTimeOffset.UtcNow));
        var tcs = new TaskCompletionSource<ConsentDecision>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pendingConsent = tcs;
        _onTransferPermissionDecided = onTransferPermissionDecided;
        _modalControlCheck.SetChecked(prompt.RequestedAccess == SessionAccessLevel.FullControl);
        var args = new Dictionary<string, object?>(StringComparer.Ordinal) { ["peer"] = prompt.Peer.Name.Value };
        ShowModal(localizer[CommonKeys.ModalConsentTitle], localizer.Format(SecurityKeys.ConsentPrompt, args));
        return tcs.Task;
    }

    public void ShowModal(string title, string message)
    {
        _titleBlock.Text = title;
        _bodyBlock.Text = message;
        IsVisible = true;
    }

    public void Hide() => CompleteConsent(isGranted: false);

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
        Background = ThemeBrushMap.ResolveTranslucent(theme, ThemeToken.Background, 220);
        _dialogCard.Background = ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated);
        _dialogCard.BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _iconBadge.Background = ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle);
        _headerIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _closeIcon.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        _closeBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        _titleBlock.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _bodyBlock.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextSecondary);
        _modalControlCheck.ApplyTheme(theme);
        _modalTransferCheck.ApplyTheme(theme);
        StyleButtons(theme);
    }

    private void CompleteConsent(bool isGranted)
    {
        IsVisible = false;
        var pending = _pendingConsent;
        _pendingConsent = null;
        if (pending is null)
        {
            return;
        }

        if (isGranted)
        {
            _onTransferPermissionDecided?.Invoke(_modalTransferCheck.IsChecked);
        }

        var access = !isGranted
            ? SessionAccessLevel.None
            : (_modalControlCheck.IsChecked ? SessionAccessLevel.FullControl : SessionAccessLevel.ViewOnly);
        pending.TrySetResult(new ConsentDecision(isGranted, access, DateTimeOffset.UtcNow));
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
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 14 };
        Grid.SetColumn(_iconBadge, 0);
        Grid.SetColumn(_titleBlock, 1);
        Grid.SetColumn(_closeBtn, 2);
        grid.Children.Add(_iconBadge);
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

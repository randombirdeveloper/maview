using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Controls;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Views;

internal sealed class SessionSideDrawer : Border
{
    private readonly ActiveSessionController _controller;
    private readonly TextBlock _chatHeader = new() { FontSize = 14, FontWeight = FontWeight.Bold };
    private readonly TextBlock _fileHeader = new() { FontSize = 14, FontWeight = FontWeight.Bold };
    private readonly StackPanel _messagesStack = new() { Spacing = 6 };
    private readonly StyledTextInput _chatInput = new(LucideIconKind.Globe, string.Empty);
    private readonly Button _sendChatBtn = new()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch,
        Padding = new Thickness(12, 8),
        CornerRadius = new CornerRadius(8)
    };

    private readonly Button _sendFileBtn = new()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch,
        Padding = new Thickness(12, 9),
        CornerRadius = new CornerRadius(8)
    };

    private readonly TextBlock _fileStatusText = new() { FontSize = 12, TextWrapping = TextWrapping.Wrap };
    private readonly List<string> _chatHistory = [];
    private ILocalizer? _localizer;
    private ThemeDefinition? _theme;

    public SessionSideDrawer(ActiveSessionController controller)
    {
        ArgumentNullException.ThrowIfNull(controller);
        _controller = controller;
        Width = 310;
        CornerRadius = new CornerRadius(12);
        Padding = new Thickness(16);
        BorderThickness = new Thickness(1);
        _sendChatBtn.Click += async (_, _) => await SendChatAsync().ConfigureAwait(true);
        _sendFileBtn.Click += async (_, _) => await SendFileBundleAsync().ConfigureAwait(true);
        Child = BuildDrawerStack();
    }

    public void ApplyLocalization(ILocalizer localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        _localizer = localizer;
        _chatHeader.Text = localizer[CommonKeys.LiveChatHeader];
        _chatInput.ConfigureText(string.Empty, localizer[CommonKeys.LiveChatPlaceholder]);
        _sendChatBtn.Content = localizer[CommonKeys.LiveChatSend];
        _fileHeader.Text = localizer[CommonKeys.LiveFileHeader];
        _sendFileBtn.Content = localizer[CommonKeys.LiveFileSendSample];
        RebuildMessages();
    }

    public void ApplyTheme(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        _theme = theme;
        Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Border);
        _chatHeader.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _fileHeader.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _fileStatusText.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Success);
        _chatInput.ApplyTheme(theme);
        _sendChatBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _sendChatBtn.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
        _sendFileBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle);
        _sendFileBtn.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        RebuildMessages();
    }

    private StackPanel BuildDrawerStack()
    {
        var scroll = new ScrollViewer { Height = 120, Content = _messagesStack };
        var stack = new StackPanel { Spacing = 10 };
        stack.Children.Add(_chatHeader);
        stack.Children.Add(scroll);
        stack.Children.Add(_chatInput);
        stack.Children.Add(_sendChatBtn);
        stack.Children.Add(new Border { Height = 1, Margin = new Thickness(0, 4) });
        stack.Children.Add(_fileHeader);
        stack.Children.Add(_sendFileBtn);
        stack.Children.Add(_fileStatusText);
        return stack;
    }

    private async Task SendChatAsync()
    {
        var text = _chatInput.Text.Trim();
        if (string.IsNullOrEmpty(text) || _localizer is null)
        {
            return;
        }

        _chatInput.SetText(string.Empty);
        var echoed = await _controller.ExchangeChannelMessageAsync(text, CancellationToken.None).ConfigureAwait(true);
        var args = new Dictionary<string, object?>(StringComparer.Ordinal) { ["text"] = echoed };
        _chatHistory.Add(_localizer.Format(CommonKeys.LiveChatPeerReply, args));
        RebuildMessages();
    }

    private async Task SendFileBundleAsync()
    {
        if (_localizer is null)
        {
            return;
        }

        await _controller.ExchangeChannelMessageAsync("FILE:diag-bundle.tar.zst:253952", CancellationToken.None).ConfigureAwait(true);
        var sizeArgs = new Dictionary<string, object?>(StringComparer.Ordinal) { ["size"] = 248 };
        var sizeText = _localizer.Format(CommonKeys.UnitKilobytes, sizeArgs);
        var msgArgs = new Dictionary<string, object?>(StringComparer.Ordinal) { ["size"] = sizeText };
        _fileStatusText.Text = _localizer.Format(CommonKeys.LiveFileTransferred, msgArgs);
    }

    private void RebuildMessages()
    {
        if (_theme is null)
        {
            return;
        }

        _messagesStack.Children.Clear();
        foreach (var line in _chatHistory)
        {
            _messagesStack.Children.Add(BuildMessageBubble(line, _theme));
        }
    }

    private static Border BuildMessageBubble(string text, ThemeDefinition theme) =>
        new()
        {
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10, 6),
            Background = ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated),
            BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Border),
            BorderThickness = new Thickness(1),
            Child = new TextBlock
            {
                Text = text,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary)
            }
        };
}

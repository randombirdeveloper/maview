using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RemoteDesk.Desktop.Controls;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Domain;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Desktop.Views;

internal sealed class SessionSideDrawer : Border
{
    private readonly ActiveSessionController _controller;
    private readonly TextBlock _chatHeader = new() { FontSize = 14, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _fileHeader = new() { FontSize = 14, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap };
    private readonly StackPanel _messagesStack = new() { Spacing = 6 };
    private readonly ScrollViewer _chatScroll = new() { Height = 120 };
    private readonly Border _chatBox = new() { CornerRadius = new CornerRadius(8), Padding = new Thickness(8), BorderThickness = new Thickness(1) };
    private readonly StyledTextInput _chatInput = new(LucideIconKind.Globe, string.Empty);
    private readonly Border _divider = new() { Height = 1, Margin = new Thickness(0, 4) };
    private readonly StackPanel _chatSection = new() { Spacing = 10 };
    private readonly StackPanel _fileSection = new() { Spacing = 10 };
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

    private readonly Button _syncClipboardBtn = new()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch,
        Padding = new Thickness(12, 9),
        CornerRadius = new CornerRadius(8)
    };

    private readonly TextBlock _fileStatusText = new() { FontSize = 12, TextWrapping = TextWrapping.Wrap };
    private readonly List<(bool IsSelf, string RawText)> _chatHistory = [];
    private SessionId? _lastSessionId;
    private int _lastTransferStatusKind;
    private ILocalizer? _localizer;
    private ThemeDefinition? _theme;

    public SessionSideDrawer(ActiveSessionController controller)
    {
        ArgumentNullException.ThrowIfNull(controller);
        _controller = controller;
        Width = 260;
        CornerRadius = new CornerRadius(12);
        Padding = new Thickness(16);
        BorderThickness = new Thickness(1);
        _chatInput.Submitted = () => _ = SendChatAsync();
        _sendChatBtn.Click += async (_, _) => await SendChatAsync().ConfigureAwait(true);
        _sendFileBtn.Click += async (_, _) => await SendFileBundleAsync().ConfigureAwait(true);
        _syncClipboardBtn.Click += async (_, _) => await SyncClipboardActionAsync().ConfigureAwait(true);
        Child = BuildDrawerStack();
    }

    public void SetStackedMode(bool isStacked)
    {
        Width = isStacked ? double.NaN : 260;
        HorizontalAlignment = isStacked ? HorizontalAlignment.Stretch : HorizontalAlignment.Right;
    }

    public void RefreshDrawer(ILocalizer localizer, ThemeDefinition theme)
    {
        var currentId = _controller.ActiveSession?.Id;
        if (currentId != _lastSessionId)
        {
            _lastSessionId = currentId;
            _chatHistory.Clear();
            _lastTransferStatusKind = 0;
        }

        UpdateSectionVisibility();
        ApplyLocalization(localizer);
        ApplyTheme(theme);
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
        _syncClipboardBtn.Content = localizer[CommonKeys.LiveClipboardSync];
        UpdateTransferStatusText(localizer);
        RebuildMessages();
    }

    public void ApplyTheme(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        _theme = theme;
        Background = ThemeBrushMap.Resolve(theme, ThemeToken.Surface);
        BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Border);
        _chatBox.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Background);
        _chatBox.BorderBrush = ThemeBrushMap.Resolve(theme, ThemeToken.Border);
        _divider.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Border);
        _chatHeader.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _fileHeader.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
        _fileStatusText.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Success);
        _chatInput.ApplyTheme(theme);
        StyleDrawerButtons(theme);
        RebuildMessages();
    }

    private void StyleDrawerButtons(ThemeDefinition theme)
    {
        _sendChatBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _sendChatBtn.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.OnPrimary);
        _sendFileBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.PrimarySubtle);
        _sendFileBtn.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.Primary);
        _syncClipboardBtn.Background = ThemeBrushMap.Resolve(theme, ThemeToken.SurfaceElevated);
        _syncClipboardBtn.Foreground = ThemeBrushMap.Resolve(theme, ThemeToken.TextPrimary);
    }

    private void UpdateSectionVisibility()
    {
        var showChat = _controller.IsChatExtensionActive;
        var showFiles = _controller.IsFileTransferAvailable;
        var showClip = _controller.IsClipboardSyncAvailable;
        _chatSection.IsVisible = showChat;
        _sendFileBtn.IsVisible = showFiles;
        _syncClipboardBtn.IsVisible = showClip;
        _fileSection.IsVisible = showFiles || showClip;
        _divider.IsVisible = showChat && (showFiles || showClip);
        IsVisible = showChat || showFiles || showClip;
    }

    private StackPanel BuildDrawerStack()
    {
        _chatScroll.Content = _messagesStack;
        _chatBox.Child = _chatScroll;
        _chatSection.Children.Add(_chatHeader);
        _chatSection.Children.Add(_chatBox);
        _chatSection.Children.Add(_chatInput);
        _chatSection.Children.Add(_sendChatBtn);
        _fileSection.Children.Add(_fileHeader);
        _fileSection.Children.Add(_sendFileBtn);
        _fileSection.Children.Add(_syncClipboardBtn);
        _fileSection.Children.Add(_fileStatusText);
        var stack = new StackPanel { Spacing = 10 };
        stack.Children.Add(_chatSection);
        stack.Children.Add(_divider);
        stack.Children.Add(_fileSection);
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
        _chatHistory.Add((true, text));
        var echoed = await _controller.ExchangeChannelMessageAsync(text, CancellationToken.None).ConfigureAwait(true);
        _chatHistory.Add((false, echoed));
        RebuildMessages();
        _chatScroll.ScrollToEnd();
    }

    private async Task SendFileBundleAsync()
    {
        if (_localizer is null)
        {
            return;
        }

        await _controller.ExchangeChannelMessageAsync("FILE:diag-bundle.tar.zst:253952", CancellationToken.None).ConfigureAwait(true);
        _lastTransferStatusKind = 1;
        UpdateTransferStatusText(_localizer);
    }

    private async Task SyncClipboardActionAsync()
    {
        if (_localizer is null)
        {
            return;
        }

        var topLevel = TopLevel.GetTopLevel(this);
        var clipText = topLevel?.Clipboard is not null
            ? await topLevel.Clipboard.GetTextAsync().ConfigureAwait(true)
            : null;
        var synced = await _controller.SyncClipboardAsync(clipText ?? string.Empty, CancellationToken.None).ConfigureAwait(true);
        if (!string.IsNullOrEmpty(synced))
        {
            _lastTransferStatusKind = 2;
            UpdateTransferStatusText(_localizer);
        }
    }

    private void UpdateTransferStatusText(ILocalizer localizer)
    {
        if (_lastTransferStatusKind == 1)
        {
            var sizeText = localizer.Format(CommonKeys.UnitKilobytes, new Dictionary<string, object?>(StringComparer.Ordinal) { ["size"] = 248 });
            _fileStatusText.Text = localizer.Format(CommonKeys.LiveFileTransferred, new Dictionary<string, object?>(StringComparer.Ordinal) { ["size"] = sizeText });
            return;
        }

        _fileStatusText.Text = _lastTransferStatusKind == 2 ? localizer[CommonKeys.LiveClipboardSynced] : string.Empty;
    }

    private void RebuildMessages()
    {
        if (_theme is null || _localizer is null)
        {
            return;
        }

        _messagesStack.Children.Clear();
        if (_chatHistory.Count == 0)
        {
            _messagesStack.Children.Add(new TextBlock
            {
                Text = _localizer[CommonKeys.LiveChatEmpty],
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap,
                Foreground = ThemeBrushMap.Resolve(_theme, ThemeToken.TextSecondary)
            });
            return;
        }

        foreach (var (isSelf, rawText) in _chatHistory)
        {
            var key = isSelf ? CommonKeys.LiveChatSelfMessage : CommonKeys.LiveChatPeerReply;
            var formatted = _localizer.Format(key, new Dictionary<string, object?>(StringComparer.Ordinal) { ["text"] = rawText });
            _messagesStack.Children.Add(BuildMessageBubble(formatted, _theme, isSelf));
        }
    }

    private static Border BuildMessageBubble(string text, ThemeDefinition theme, bool isSelf) =>
        new()
        {
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10, 6),
            Background = ThemeBrushMap.Resolve(theme, isSelf ? ThemeToken.PrimarySubtle : ThemeToken.SurfaceElevated),
            BorderBrush = ThemeBrushMap.Resolve(theme, isSelf ? ThemeToken.Primary : ThemeToken.Border),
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

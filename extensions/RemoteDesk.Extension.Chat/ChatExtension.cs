using RemoteDesk.Extensions.Abstractions;

namespace RemoteDesk.Extension.Chat;

public sealed class ChatExtension : ExtensionBase
{
    private static readonly ExtensionManifest StaticManifest = new(
        new ExtensionId("remotedesk.chat"),
        "1.0.0",
        "1.0.0",
        "RemoteDesk.Extension.Chat.dll",
        "RemoteDesk.Extension.Chat.ChatExtension",
        [ExtensionPermission.SessionChannel, ExtensionPermission.UiSessionPanel],
        []);

    public override ExtensionManifest Manifest => StaticManifest;

    protected override ValueTask OnLoadAsync(IExtensionContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.RequirePermission(ExtensionPermission.SessionChannel);
        context.RequirePermission(ExtensionPermission.UiSessionPanel);
        context.RegisterSessionChannel(new ChatChannelContribution());
        context.RegisterSessionPanel(new ChatPanelContribution());
        return ValueTask.CompletedTask;
    }

    protected override ValueTask OnUnloadAsync(CancellationToken cancellationToken) =>
        ValueTask.CompletedTask;
}

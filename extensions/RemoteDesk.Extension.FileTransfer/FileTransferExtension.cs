using RemoteDesk.Extensions.Abstractions;

namespace RemoteDesk.Extension.FileTransfer;

public sealed class FileTransferExtension : ExtensionBase
{
    private static readonly ExtensionManifest StaticManifest = new(
        new ExtensionId("remotedesk.filetransfer"),
        "1.0.0",
        "1.0.0",
        "RemoteDesk.Extension.FileTransfer.dll",
        "RemoteDesk.Extension.FileTransfer.FileTransferExtension",
        [ExtensionPermission.SessionChannel, ExtensionPermission.FsRead, ExtensionPermission.FsWrite],
        []);

    public override ExtensionManifest Manifest => StaticManifest;

    protected override ValueTask OnLoadAsync(IExtensionContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.RequirePermission(ExtensionPermission.SessionChannel);
        context.RequirePermission(ExtensionPermission.FsRead);
        context.RequirePermission(ExtensionPermission.FsWrite);
        context.RegisterSessionChannel(new FileTransferChannelContribution());
        context.RegisterMenu(new FileTransferMenuContribution());
        return ValueTask.CompletedTask;
    }

    protected override ValueTask OnUnloadAsync(CancellationToken cancellationToken) =>
        ValueTask.CompletedTask;
}

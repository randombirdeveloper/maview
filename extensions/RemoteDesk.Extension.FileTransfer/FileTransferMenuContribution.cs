using RemoteDesk.Extensions.Abstractions.Contributions;

namespace RemoteDesk.Extension.FileTransfer;

internal sealed class FileTransferMenuContribution : IMenuContribution
{
    public string MenuId => "remotedesk.filetransfer.send";

    public string LabelKey => "filetransfer.menu.send";
}

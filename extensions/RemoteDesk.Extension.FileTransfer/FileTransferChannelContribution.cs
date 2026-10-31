using RemoteDesk.Extensions.Abstractions.Contributions;

namespace RemoteDesk.Extension.FileTransfer;

internal sealed class FileTransferChannelContribution : ISessionChannelContribution
{
    public string ChannelName => "remotedesk.filetransfer.channel";
}

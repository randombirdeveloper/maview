using RemoteDesk.Extensions.Abstractions.Contributions;

namespace RemoteDesk.Extension.Chat;

internal sealed class ChatChannelContribution : ISessionChannelContribution
{
    public string ChannelName => "remotedesk.chat.channel";
}

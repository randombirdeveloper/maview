using RemoteDesk.Extensions.Abstractions.Contributions;

namespace RemoteDesk.Extension.Chat;

internal sealed class ChatPanelContribution : ISessionPanelContribution
{
    public string PanelId => "remotedesk.chat.panel";

    public string TitleKey => "chat.panel.title";
}

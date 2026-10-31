using RemoteDesk.Extensions.Abstractions.Contributions;

namespace RemoteDesk.Extensions.Abstractions;

public interface IExtensionContext
{
    ExtensionId ExtensionId { get; }

    void RequirePermission(ExtensionPermission permission);

    void RegisterMenu(IMenuContribution contribution);

    void RegisterSessionPanel(ISessionPanelContribution contribution);

    void RegisterSessionChannel(ISessionChannelContribution contribution);

    void RegisterLocale(ILocaleContribution contribution);
}

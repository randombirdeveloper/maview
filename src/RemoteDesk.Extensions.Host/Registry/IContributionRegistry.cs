using RemoteDesk.Extensions.Abstractions;

namespace RemoteDesk.Extensions.Host.Registry;

public interface IContributionRegistry
{
    IReadOnlyList<RegisteredMenu> Menus { get; }

    IReadOnlyList<RegisteredSessionPanel> SessionPanels { get; }

    IReadOnlyList<RegisteredSessionChannel> SessionChannels { get; }

    void RemoveAll(ExtensionId ownerId);
}

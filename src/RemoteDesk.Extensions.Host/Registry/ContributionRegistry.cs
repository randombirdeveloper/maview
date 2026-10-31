using RemoteDesk.Extensions.Abstractions;
using RemoteDesk.Extensions.Abstractions.Contributions;
using RemoteDesk.Extensions.Host.Permissions;
using RemoteDesk.Localization.Abstractions;

namespace RemoteDesk.Extensions.Host.Registry;

internal sealed class ContributionRegistry(ILocaleCatalog localeCatalog) : IContributionRegistry
{
    private readonly List<RegisteredMenu> _menus = [];
    private readonly List<RegisteredSessionPanel> _panels = [];
    private readonly List<RegisteredSessionChannel> _channels = [];
    private readonly Dictionary<ExtensionId, List<string>> _localeModules = [];

    public IReadOnlyList<RegisteredMenu> Menus => _menus;

    public IReadOnlyList<RegisteredSessionPanel> SessionPanels => _panels;

    public IReadOnlyList<RegisteredSessionChannel> SessionChannels => _channels;

    public void AddMenu(ExtensionId ownerId, IMenuContribution contribution) =>
        _menus.Add(new RegisteredMenu(ownerId, contribution.MenuId, contribution.LabelKey));

    public void RequireOrRegisterPanel(
        ExtensionId ownerId,
        ISessionPanelContribution contribution,
        PermissionGate permissionGate)
    {
        permissionGate.Verify(ownerId, ExtensionPermission.UiSessionPanel);
        _panels.Add(new RegisteredSessionPanel(ownerId, contribution.PanelId, contribution.TitleKey));
    }

    public void RequireOrRegisterChannel(
        ExtensionId ownerId,
        ISessionChannelContribution contribution,
        PermissionGate permissionGate)
    {
        permissionGate.Verify(ownerId, ExtensionPermission.SessionChannel);
        _channels.Add(new RegisteredSessionChannel(ownerId, contribution.ChannelName));
    }

    public void AddLocale(ExtensionId ownerId, ILocaleContribution contribution)
    {
        if (!_localeModules.TryGetValue(ownerId, out var modules))
        {
            modules = [];
            _localeModules[ownerId] = modules;
        }

        modules.Add(contribution.ModuleName);
        foreach (var (lang, entries) in contribution.LanguageBundles)
        {
            localeCatalog.RegisterBundle(lang, contribution.ModuleName, entries);
        }
    }

    public void RemoveAll(ExtensionId ownerId)
    {
        _menus.RemoveAll(m => m.OwnerId == ownerId);
        _panels.RemoveAll(p => p.OwnerId == ownerId);
        _channels.RemoveAll(c => c.OwnerId == ownerId);
        if (_localeModules.Remove(ownerId, out var modules))
        {
            foreach (var module in modules)
            {
                localeCatalog.UnregisterModule(module);
            }
        }
    }
}

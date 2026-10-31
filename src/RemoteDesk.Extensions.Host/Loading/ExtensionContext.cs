using RemoteDesk.Extensions.Abstractions;
using RemoteDesk.Extensions.Abstractions.Contributions;
using RemoteDesk.Extensions.Host.Permissions;
using RemoteDesk.Extensions.Host.Registry;

namespace RemoteDesk.Extensions.Host.Loading;

internal sealed class ExtensionContext(
    ExtensionId extensionId,
    PermissionGate permissionGate,
    ContributionRegistry registry) : IExtensionContext
{
    public ExtensionId ExtensionId => extensionId;

    public void RequirePermission(ExtensionPermission permission) =>
        permissionGate.Verify(extensionId, permission);

    public void RegisterMenu(IMenuContribution contribution)
    {
        ArgumentNullException.ThrowIfNull(contribution);
        registry.AddMenu(extensionId, contribution);
    }

    public void RegisterSessionPanel(ISessionPanelContribution contribution)
    {
        ArgumentNullException.ThrowIfNull(contribution);
        registry.RequireOrRegisterPanel(extensionId, contribution, permissionGate);
    }

    public void RegisterSessionChannel(ISessionChannelContribution contribution)
    {
        ArgumentNullException.ThrowIfNull(contribution);
        registry.RequireOrRegisterChannel(extensionId, contribution, permissionGate);
    }

    public void RegisterLocale(ILocaleContribution contribution)
    {
        ArgumentNullException.ThrowIfNull(contribution);
        registry.AddLocale(extensionId, contribution);
    }
}

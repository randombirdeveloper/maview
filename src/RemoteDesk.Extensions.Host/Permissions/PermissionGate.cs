using RemoteDesk.Extensions.Abstractions;

namespace RemoteDesk.Extensions.Host.Permissions;

internal sealed class PermissionGate
{
    private readonly Dictionary<ExtensionId, HashSet<ExtensionPermission>> _granted = [];

    public void GrantDeclaredPermissions(ExtensionManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        _granted[manifest.Id] = manifest.Permissions.ToHashSet();
    }

    public void RevokeAll(ExtensionId extensionId) =>
        _granted.Remove(extensionId);

    public void Verify(ExtensionId extensionId, ExtensionPermission permission)
    {
        if (!_granted.TryGetValue(extensionId, out var set) || !set.Contains(permission))
        {
            throw new PermissionDeniedException(extensionId, permission);
        }
    }
}

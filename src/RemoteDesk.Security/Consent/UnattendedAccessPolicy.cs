using RemoteDesk.Domain;

namespace RemoteDesk.Security.Consent;

public sealed class UnattendedAccessPolicy
{
    private readonly HashSet<PeerId> _approvedPeers = [];

    public bool IsEnabled { get; private set; }

    public SessionAccessLevel DefaultAccessLevel { get; private set; } = SessionAccessLevel.ViewOnly;

    public void Enable(SessionAccessLevel accessLevel)
    {
        if (accessLevel == SessionAccessLevel.None)
        {
            throw new ArgumentException("Unattended access level cannot be None.", nameof(accessLevel));
        }

        IsEnabled = true;
        DefaultAccessLevel = accessLevel;
    }

    public void Disable() => IsEnabled = false;

    public void ApprovePeer(PeerId peerId) => _approvedPeers.Add(peerId);

    public bool CanAutoApprove(PeerId peerId) => IsEnabled && _approvedPeers.Contains(peerId);
}

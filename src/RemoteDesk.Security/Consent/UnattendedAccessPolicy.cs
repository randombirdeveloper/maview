using RemoteDesk.Domain;

namespace RemoteDesk.Security.Consent;

public sealed class UnattendedAccessPolicy
{
    private readonly HashSet<PeerId> _approvedPeers = [];

    public bool IsEnabled { get; private set; }

    public SessionAccessLevel DefaultAccessLevel { get; private set; } = SessionAccessLevel.ViewOnly;

    public PeerId LocalPeerId { get; private set; } = new("482 910 337");

    public bool RequirePairingCode { get; private set; } = true;

    public bool AllowTrustedPasswordless { get; private set; } = true;

    public bool RequireInteractiveConsent { get; private set; } = true;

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

    public void RevokePeer(PeerId peerId) => _approvedPeers.Remove(peerId);

    public bool IsTrustedPeer(PeerId peerId) => _approvedPeers.Contains(peerId);

    public bool CanAutoApprove(PeerId peerId) =>
        !RequireInteractiveConsent || (IsEnabled && _approvedPeers.Contains(peerId));

    public void SetLocalPeerId(PeerId localPeerId) => LocalPeerId = localPeerId;

    public void ConfigureConsentPolicy(bool requireInteractiveConsent, SessionAccessLevel defaultAccessLevel)
    {
        if (defaultAccessLevel == SessionAccessLevel.None)
        {
            throw new ArgumentException("Default access level cannot be None.", nameof(defaultAccessLevel));
        }

        RequireInteractiveConsent = requireInteractiveConsent;
        DefaultAccessLevel = defaultAccessLevel;
    }

    public void ConfigurePairingPolicy(bool requirePairingCode, bool allowTrustedPasswordless)
    {
        RequirePairingCode = requirePairingCode;
        AllowTrustedPasswordless = allowTrustedPasswordless;
    }

    public bool RequiresPairingCodeFor(PeerId peerId)
    {
        if (!RequirePairingCode)
        {
            return false;
        }

        if (AllowTrustedPasswordless && _approvedPeers.Contains(peerId))
        {
            return false;
        }

        return true;
    }
}

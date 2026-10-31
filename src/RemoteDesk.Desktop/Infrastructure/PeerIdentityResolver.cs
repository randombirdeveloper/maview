using RemoteDesk.Domain;

namespace RemoteDesk.Desktop.Infrastructure;

internal static class PeerIdentityResolver
{
    public static PeerIdentity Resolve(string peerIdText, string? peerNameHint)
    {
        var cleanId = UserPreferencesStore.NormalizePeerId(peerIdText);
        var resolvedName = string.IsNullOrWhiteSpace(peerNameHint) ? ResolveDefaultPeerName(cleanId) : peerNameHint;
        return new PeerIdentity(new PeerId(cleanId), new PeerName(resolvedName));
    }

    private static string ResolveDefaultPeerName(string cleanId) =>
        cleanId switch
        {
            "739 104 825" => "Workstation-PRO",
            "518 209 441" => "Design-Studio-X1",
            "309 884 112" => "Production-Node",
            _ => $"Maview-Node ({cleanId})"
        };
}

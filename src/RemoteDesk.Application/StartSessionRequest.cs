using System.Globalization;
using System.Text;
using RemoteDesk.Domain;

namespace RemoteDesk.Application;

public sealed record StartSessionRequest(
    PeerIdentity Peer,
    SessionDirection Direction,
    SessionAccessLevel RequestedAccess)
{
    public string? PairingCode { get; init; }

    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append(CultureInfo.InvariantCulture, $"Peer = {Peer}, Direction = {Direction}, RequestedAccess = {RequestedAccess}, PairingCode = [REDACTED]");
        return true;
    }
}

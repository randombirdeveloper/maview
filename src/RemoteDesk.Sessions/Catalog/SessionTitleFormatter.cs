using System.Diagnostics;
using RemoteDesk.Domain;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;

namespace RemoteDesk.Sessions.Catalog;

internal sealed class SessionTitleFormatter(ILocalizer localizer)
{
    public string Format(SessionRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        var args = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["peer"] = record.Peer.Name.Value
        };

        return record.Direction switch
        {
            SessionDirection.Incoming => localizer.Format(SessionKeys.IncomingTitle, args),
            SessionDirection.Outgoing => localizer.Format(SessionKeys.OutgoingTitle, args),
            _ => throw new UnreachableException()
        };
    }
}

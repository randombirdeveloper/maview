using RemoteDesk.Domain;

namespace RemoteDesk.Localization.Keys;

public static class SessionKeys
{
    public static readonly LocaleKey ListTitle = new("sessions.list.title");
    public static readonly LocaleKey ListEmpty = new("sessions.list.empty");
    public static readonly LocaleKey IncomingTitle = new("sessions.item.incoming");
    public static readonly LocaleKey OutgoingTitle = new("sessions.item.outgoing");
    public static readonly LocaleKey Duration = new("sessions.item.duration");
    public static readonly LocaleKey Count = new("sessions.count");
}

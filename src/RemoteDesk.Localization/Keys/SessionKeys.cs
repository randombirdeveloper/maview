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
    public static readonly LocaleKey SearchPlaceholder = new("sessions.list.search_placeholder");
    public static readonly LocaleKey SweepExpiredAction = new("sessions.action.sweep_expired");
    public static readonly LocaleKey BadgeVerified = new("sessions.badge.verified");
    public static readonly LocaleKey BadgeActive = new("sessions.badge.active");
}

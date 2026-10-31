namespace RemoteDesk.Domain;

public sealed record SessionEvent(SessionEventKind Kind, DateTimeOffset OccurredAt)
{
    public static SessionEvent Started(DateTimeOffset occurredAt) =>
        new(SessionEventKind.Started, occurredAt);

    public static SessionEvent Ended(DateTimeOffset occurredAt) =>
        new(SessionEventKind.Ended, occurredAt);
}

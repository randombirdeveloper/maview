namespace RemoteDesk.Sessions.Retention;

public sealed record RetentionPolicy(TimeSpan MaxAge)
{
    public static readonly RetentionPolicy Default = new(TimeSpan.FromDays(90));
}

namespace RemoteDesk.Domain.Tests;

public sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    public DateTimeOffset CurrentUtcNow { get; set; } = utcNow;

    public override DateTimeOffset GetUtcNow() => CurrentUtcNow;
}

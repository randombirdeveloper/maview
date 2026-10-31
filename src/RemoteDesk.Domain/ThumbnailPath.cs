namespace RemoteDesk.Domain;

public readonly record struct ThumbnailPath
{
    public ThumbnailPath(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
    }

    public string Value { get; }

    public override string ToString() => Value;
}

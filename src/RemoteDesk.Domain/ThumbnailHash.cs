namespace RemoteDesk.Domain;

public readonly record struct ThumbnailHash
{
    public ThumbnailHash(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.ToUpperInvariant();
    }

    public string Value { get; }

    public override string ToString() => Value;
}

namespace RemoteDesk.Domain;

public readonly record struct PeerId
{
    public PeerId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim();
    }

    public string Value { get; }

    public override string ToString() => Value;
}

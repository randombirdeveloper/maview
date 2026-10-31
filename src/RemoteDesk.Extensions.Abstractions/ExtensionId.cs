namespace RemoteDesk.Extensions.Abstractions;

public readonly record struct ExtensionId
{
    public ExtensionId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim();
    }

    public string Value { get; }

    public override string ToString() => Value;
}

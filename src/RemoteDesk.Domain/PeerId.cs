namespace RemoteDesk.Domain;

public readonly record struct PeerId
{
    public PeerId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        var trimmed = value.Trim();
        var digits = new string(trimmed.Where(char.IsAsciiDigit).ToArray());
        Value = digits.Length == 9 ? $"{digits[..3]} {digits[3..6]} {digits[6..9]}" : trimmed;
    }

    public string Value { get; }

    public override string ToString() => Value;
}

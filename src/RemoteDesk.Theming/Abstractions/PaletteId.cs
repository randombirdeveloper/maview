namespace RemoteDesk.Theming.Abstractions;

public readonly record struct PaletteId
{
    public static readonly PaletteId Red = new("red");
    public static readonly PaletteId Green = new("green");
    public static readonly PaletteId Blue = new("blue");
    public static readonly PaletteId Yellow = new("yellow");
    public static readonly PaletteId Orange = new("orange");

    public PaletteId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
    }

    public string Value { get; }

    public override string ToString() => Value;
}

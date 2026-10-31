namespace RemoteDesk.Theming.Abstractions;

public readonly record struct SchemeId
{
    public static readonly SchemeId Light = new("light");
    public static readonly SchemeId Dark = new("dark");
    public static readonly SchemeId Gray = new("gray");
    public static readonly SchemeId DarkGray = new("dark_gray");

    public SchemeId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
    }

    public string Value { get; }

    public override string ToString() => Value;
}

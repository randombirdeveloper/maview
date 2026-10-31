namespace RemoteDesk.Extensions.Abstractions;

public readonly record struct ExtensionPermission
{
    public static readonly ExtensionPermission SessionChannel = new("session.channel");
    public static readonly ExtensionPermission UiSessionPanel = new("ui.session-panel");
    public static readonly ExtensionPermission FsRead = new("fs.read");
    public static readonly ExtensionPermission FsWrite = new("fs.write");
    public static readonly ExtensionPermission Clipboard = new("clipboard");
    public static readonly ExtensionPermission Network = new("network");

    public ExtensionPermission(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim();
    }

    public string Value { get; }

    public override string ToString() => Value;
}

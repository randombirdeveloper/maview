using System.Globalization;
using System.Runtime.InteropServices;

namespace RemoteDesk.Theming.Tokens;

[StructLayout(LayoutKind.Auto)]
public readonly record struct ThemeColor(byte Red, byte Green, byte Blue)
{
    public static ThemeColor FromHex(string hex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hex);
        var span = hex.AsSpan().Trim();
        if (span.StartsWith("#", StringComparison.Ordinal))
        {
            span = span[1..];
        }

        if (span.Length != 6)
        {
            throw new ArgumentException("Hex color must be 6 characters.", nameof(hex));
        }

        var r = byte.Parse(span[..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        var g = byte.Parse(span.Slice(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        var b = byte.Parse(span.Slice(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return new ThemeColor(r, g, b);
    }

    public double RelativeLuminance()
    {
        var r = Linearize(Red);
        var g = Linearize(Green);
        var b = Linearize(Blue);
        return (0.2126 * r) + (0.7152 * g) + (0.0722 * b);
    }

    public string ToHex() =>
        string.Create(CultureInfo.InvariantCulture, $"#{Red:X2}{Green:X2}{Blue:X2}");

    private static double Linearize(byte channel)
    {
        var v = channel / 255.0;
        return v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
    }
}

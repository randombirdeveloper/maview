using System.Globalization;
using System.Text;

namespace RemoteDesk.Security.Pairing;

public sealed record PairingCode
{
    public PairingCode(string value, DateTimeOffset expiresAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (value.Length != 6 || !value.All(char.IsAsciiDigit))
        {
            throw new ArgumentException("Pairing code must be a 6-digit numeric string.", nameof(value));
        }

        Value = value;
        ExpiresAtUtc = expiresAtUtc;
    }

    public string Value { get; }

    public DateTimeOffset ExpiresAtUtc { get; }

    public bool IsExpired(DateTimeOffset nowUtc) => nowUtc >= ExpiresAtUtc;

    public override string ToString() => $"PairingCode {{ Value = [REDACTED], ExpiresAtUtc = {ExpiresAtUtc:O} }}";

    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append(CultureInfo.InvariantCulture, $"Value = [REDACTED], ExpiresAtUtc = {ExpiresAtUtc:O}");
        return true;
    }
}

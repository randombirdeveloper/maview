using System.Globalization;
using System.Security.Cryptography;

namespace RemoteDesk.Security.Pairing;

internal sealed class PairingCodeGenerator(TimeProvider timeProvider)
{
    private static readonly TimeSpan DefaultTtl = TimeSpan.FromMinutes(5);

    public PairingCode Generate(TimeSpan? ttl = null)
    {
        var number = RandomNumberGenerator.GetInt32(0, 1_000_000);
        var text = number.ToString("D6", CultureInfo.InvariantCulture);
        var expiresAt = timeProvider.GetUtcNow() + (ttl ?? DefaultTtl);
        return new PairingCode(text, expiresAt);
    }
}

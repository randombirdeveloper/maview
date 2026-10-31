using System.Security.Cryptography;
using System.Text;

namespace RemoteDesk.Security.Pairing;

public sealed class PairingCodeValidator(TimeProvider timeProvider, int maxFailedAttempts = 5)
{
    private PairingCode? _activeCode;
    private int _failedAttempts;

    public bool IsLockedOut => _failedAttempts >= maxFailedAttempts;

    public PairingCode? ActiveCode => _activeCode;

    public int FailedAttempts => _failedAttempts;

    public void Issue(PairingCode code)
    {
        ArgumentNullException.ThrowIfNull(code);
        _activeCode = code;
        _failedAttempts = 0;
    }

    public bool TryRedeem(string? candidate)
    {
        var normalized = PairingCodeParser.Normalize(candidate);
        if (IsLockedOut || _activeCode is null || string.IsNullOrEmpty(normalized))
        {
            _failedAttempts++;
            return false;
        }

        if (_activeCode.IsExpired(timeProvider.GetUtcNow()) || !ConstantTimeEquals(_activeCode.Value, normalized))
        {
            _failedAttempts++;
            return false;
        }

        _activeCode = null;
        _failedAttempts = 0;
        return true;
    }

    private static bool ConstantTimeEquals(string expected, string actual)
    {
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var actualBytes = Encoding.UTF8.GetBytes(actual);
        return CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
    }
}

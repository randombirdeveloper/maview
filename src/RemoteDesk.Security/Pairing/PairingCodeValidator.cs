using System.Security.Cryptography;
using System.Text;

namespace RemoteDesk.Security.Pairing;

public sealed class PairingCodeValidator
{
    private readonly TimeProvider _timeProvider;
    private readonly int _maxFailedAttempts;
    private readonly Lock _sync = new();
    private PairingCode? _activeCode;
    private int _failedAttempts;
    private DateTimeOffset? _lockedOutUntilUtc;

    public PairingCodeValidator(TimeProvider timeProvider, int maxFailedAttempts = 5)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        if (maxFailedAttempts <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxFailedAttempts), "Max failed attempts must be positive.");
        }

        _timeProvider = timeProvider;
        _maxFailedAttempts = maxFailedAttempts;
    }

    public bool IsLockedOut
    {
        get
        {
            lock (_sync)
            {
                if (_lockedOutUntilUtc.HasValue)
                {
                    if (_timeProvider.GetUtcNow() >= _lockedOutUntilUtc.Value)
                    {
                        _lockedOutUntilUtc = null;
                        _failedAttempts = 0;
                        return false;
                    }

                    return true;
                }

                return _failedAttempts >= _maxFailedAttempts;
            }
        }
    }

    public PairingCode? ActiveCode
    {
        get
        {
            lock (_sync)
            {
                return _activeCode;
            }
        }
    }

    public int FailedAttempts
    {
        get
        {
            lock (_sync)
            {
                return _failedAttempts;
            }
        }
    }

    public void Issue(PairingCode code)
    {
        ArgumentNullException.ThrowIfNull(code);
        lock (_sync)
        {
            _activeCode = code;
            if (!IsLockedOut)
            {
                _failedAttempts = 0;
            }
        }
    }

    public bool TryRedeem(string? candidate)
    {
        var normalized = PairingCodeParser.Normalize(candidate);
        lock (_sync)
        {
            if (IsLockedOut || _activeCode is null || string.IsNullOrEmpty(normalized))
            {
                RecordFailure();
                return false;
            }

            if (_activeCode.IsExpired(_timeProvider.GetUtcNow()) || !ConstantTimeEquals(_activeCode.Value, normalized))
            {
                RecordFailure();
                return false;
            }

            _activeCode = null;
            _failedAttempts = 0;
            _lockedOutUntilUtc = null;
            return true;
        }
    }

    private void RecordFailure()
    {
        _failedAttempts++;
        if (_failedAttempts >= _maxFailedAttempts)
        {
            _lockedOutUntilUtc = _timeProvider.GetUtcNow().AddMinutes(5);
        }
    }

    private static bool ConstantTimeEquals(string expected, string actual)
    {
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var actualBytes = Encoding.UTF8.GetBytes(actual);
        return CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
    }
}

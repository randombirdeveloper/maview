using RemoteDesk.Domain;

namespace RemoteDesk.Application;

public sealed class InvalidPairingCodeException : RemoteDeskException
{
    private static readonly LocaleKey InvalidKey = new("errors.security.invalid_pairing_code");
    private static readonly LocaleKey LockedOutKey = new("errors.security.pairing_locked_out");

    public InvalidPairingCodeException()
    {
    }

    public InvalidPairingCodeException(string? message)
        : base(message)
    {
    }

    public InvalidPairingCodeException(string? message, Exception? innerException)
        : base(message, innerException)
    {
    }

    public InvalidPairingCodeException(PeerId peerId, bool isLockedOut = false)
        : base($"Pairing code validation failed for peer {peerId.Value}.")
    {
        PeerId = peerId;
        IsLockedOut = isLockedOut;
    }

    public PeerId? PeerId { get; }

    public bool IsLockedOut { get; }

    public override LocaleKey MessageKey => IsLockedOut ? LockedOutKey : InvalidKey;
}

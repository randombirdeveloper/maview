using RemoteDesk.Domain;

namespace RemoteDesk.Application;

public sealed class ConsentDeniedException : RemoteDeskException
{
    private static readonly LocaleKey ErrorKey = new("errors.security.consent_denied");

    public ConsentDeniedException()
    {
    }

    public ConsentDeniedException(string? message)
        : base(message)
    {
    }

    public ConsentDeniedException(string? message, Exception? innerException)
        : base(message, innerException)
    {
    }

    public ConsentDeniedException(PeerId peerId)
        : base($"Consent was denied for peer {peerId.Value}.")
    {
        PeerId = peerId;
    }

    public PeerId? PeerId { get; }

    public override LocaleKey MessageKey => ErrorKey;
}

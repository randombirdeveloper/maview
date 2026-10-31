using RemoteDesk.Domain;

namespace RemoteDesk.Application;

public sealed class SelfConnectionException : RemoteDeskException
{
    private static readonly LocaleKey ErrorKey = new("errors.session.self_connection");

    public SelfConnectionException()
    {
    }

    public SelfConnectionException(string? message)
        : base(message)
    {
    }

    public SelfConnectionException(string? message, Exception? innerException)
        : base(message, innerException)
    {
    }

    public SelfConnectionException(PeerId peerId)
        : base($"Cannot establish a remote session with local peer {peerId.Value}.")
    {
        PeerId = peerId;
    }

    public PeerId? PeerId { get; }

    public override LocaleKey MessageKey => ErrorKey;
}

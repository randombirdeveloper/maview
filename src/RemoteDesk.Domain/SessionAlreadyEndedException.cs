namespace RemoteDesk.Domain;

public sealed class SessionAlreadyEndedException : RemoteDeskException
{
    private static readonly LocaleKey ErrorKey = new("errors.session.already_ended");

    public SessionAlreadyEndedException()
    {
    }

    public SessionAlreadyEndedException(string? message)
        : base(message)
    {
    }

    public SessionAlreadyEndedException(string? message, Exception? innerException)
        : base(message, innerException)
    {
    }

    public SessionAlreadyEndedException(SessionId sessionId)
        : base($"Session {sessionId} has already ended.")
    {
        SessionId = sessionId;
    }

    public SessionId? SessionId { get; }

    public override LocaleKey MessageKey => ErrorKey;
}

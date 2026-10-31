namespace RemoteDesk.Domain;

public sealed class SessionThumbnailMismatchException : RemoteDeskException
{
    private static readonly LocaleKey ErrorKey = new("errors.session.thumbnail_mismatch");

    public SessionThumbnailMismatchException()
    {
    }

    public SessionThumbnailMismatchException(string? message)
        : base(message)
    {
    }

    public SessionThumbnailMismatchException(string? message, Exception? innerException)
        : base(message, innerException)
    {
    }

    public SessionThumbnailMismatchException(SessionId expectedId, SessionId actualId)
        : base($"Thumbnail session {actualId} does not match session {expectedId}.")
    {
        ExpectedId = expectedId;
        ActualId = actualId;
    }

    public SessionId? ExpectedId { get; }
    public SessionId? ActualId { get; }

    public override LocaleKey MessageKey => ErrorKey;
}

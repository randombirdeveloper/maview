namespace RemoteDesk.Domain;

public abstract class RemoteDeskException : Exception
{
    private static readonly LocaleKey DefaultLocaleKey = new("errors.general.unexpected");

    protected RemoteDeskException()
        : base(DefaultLocaleKey.Value)
    {
    }

    protected RemoteDeskException(string? message)
        : base(message)
    {
    }

    protected RemoteDeskException(string? message, Exception? innerException)
        : base(message, innerException)
    {
    }

    public virtual LocaleKey MessageKey => DefaultLocaleKey;
}

namespace RemoteDesk.Application;

public abstract class SessionHandlerBase<TRequest, TResult>
{
    public async Task<TResult> HandleAsync(TRequest request, CancellationToken cancellationToken)
    {
        Validate(request);
        await AuthorizeAsync(request, cancellationToken).ConfigureAwait(false);
        var result = await ExecuteAsync(request, cancellationToken).ConfigureAwait(false);
        await AuditAsync(request, result, cancellationToken).ConfigureAwait(false);
        return result;
    }

    protected abstract void Validate(TRequest request);

    protected abstract Task AuthorizeAsync(TRequest request, CancellationToken cancellationToken);

    protected abstract Task<TResult> ExecuteAsync(TRequest request, CancellationToken cancellationToken);

    protected abstract Task AuditAsync(TRequest request, TResult result, CancellationToken cancellationToken);
}

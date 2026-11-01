namespace RemoteDesk.Application;

public abstract class SessionHandlerBase<TRequest, TResult, TAuth>
{
    public async Task<TResult> HandleAsync(TRequest request, CancellationToken cancellationToken)
    {
        Validate(request);
        var auth = await AuthorizeAsync(request, cancellationToken).ConfigureAwait(false);
        TResult result;
        try
        {
            result = await ExecuteAsync(request, auth, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception)
        {
            await CompensateAsync(request, auth, cancellationToken).ConfigureAwait(false);
            throw;
        }

        await AuditAsync(request, result, cancellationToken).ConfigureAwait(false);
        return result;
    }

    protected abstract void Validate(TRequest request);

    protected abstract Task<TAuth> AuthorizeAsync(TRequest request, CancellationToken cancellationToken);

    protected abstract Task<TResult> ExecuteAsync(TRequest request, TAuth auth, CancellationToken cancellationToken);

    protected virtual Task CompensateAsync(TRequest request, TAuth auth, CancellationToken cancellationToken) =>
        Task.CompletedTask;

    protected abstract Task AuditAsync(TRequest request, TResult result, CancellationToken cancellationToken);
}

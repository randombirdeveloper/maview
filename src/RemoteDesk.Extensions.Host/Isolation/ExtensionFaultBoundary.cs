using RemoteDesk.Extensions.Host.Permissions;

namespace RemoteDesk.Extensions.Host.Isolation;

internal sealed class ExtensionFaultBoundary
{
    public static async ValueTask<bool> TryExecuteAsync(
        Func<CancellationToken, ValueTask> action,
        CancellationToken cancellationToken)
    {
        try
        {
            await action(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (PermissionDeniedException)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (IsRecoverableExtensionFailure(ex))
        {
            return false;
        }
    }

    private static bool IsRecoverableExtensionFailure(Exception exception) =>
        exception is not OutOfMemoryException and not StackOverflowException;
}
